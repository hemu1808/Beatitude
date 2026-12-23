"""Fail closed on incomplete mobile release artifacts. No network or publication."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import plistlib
import re
import shutil
import subprocess
import sys
from xml.etree import ElementTree
from zipfile import ZipFile

BUNDLE = 'com.hemu1808.beatitude'


def require(condition, message):
    if not condition:
        raise ValueError(message)


def number(value):
    require(re.fullmatch(r'[1-9][0-9]{0,9}', value) and int(value) <= 2100000000,
            'Use a positive build number up to 2100000000.')
    return value


def existing_one(root, pattern):
    found = list(root.rglob(pattern))
    require(len(found) == 1, f'Expected exactly one {pattern} in {root}.')
    return found[0]


def check_android_contents(bundle):
    with ZipFile(bundle) as archive:
        names = set(archive.namelist())
        for item in ['BundleConfig.pb', 'base/manifest/AndroidManifest.xml',
                     'base/lib/arm64-v8a/libil2cpp.so', 'base/lib/arm64-v8a/libunity.so']:
            require(item in names and archive.getinfo(item).file_size > 0, f'Missing {item}.')
        symbols = [name for name in names if name.startswith('BUNDLE-METADATA/com.android.tools.build.debugsymbols/arm64-v8a/')
                   and 'libil2cpp' in name and archive.getinfo(name).file_size > 0]
        require(symbols, 'Missing embedded ARM64 IL2CPP symbols.')


def verify_android_identity(bundle, build, tool):
    manifest = subprocess.check_output(['java', '-jar', str(tool), 'dump', 'manifest',
                                        '--bundle=' + str(bundle), '--module=base'], text=True)
    root = ElementTree.fromstring(manifest)
    android = '{http://schemas.android.com/apk/res/android}'
    require(root.tag == 'manifest' and root.get('package') == BUNDLE, 'Unexpected Android application identifier.')
    require(root.get(android + 'versionCode') == number(build) and
            root.get(android + 'versionCodeMajor', '0') == '0', 'Unexpected Android version code.')


def verify_android(bundle, fingerprint):
    check_android_contents(bundle)
    java = ['-J-Duser.language=en', '-J-Duser.country=US']
    result = subprocess.check_output(['jarsigner', *java, '-verify', str(bundle)], text=True)
    require('jar verified.' in result and 'unsigned entries' not in result.lower(),
            'AAB signature check failed or found unsigned entries.')
    certificate = subprocess.check_output(['keytool', *java, '-printcert', '-jarfile', str(bundle)], text=True)
    digest = re.search(r'SHA256:\s*([0-9A-F:]+)', certificate)
    expected = fingerprint.replace(':', '').strip().upper()
    require(re.fullmatch('[0-9A-F]{64}', expected) and digest and digest[1].replace(':', '') == expected,
            'AAB signer does not match ANDROID_UPLOAD_SHA256.')


def check_ios_contents(package, build):
    with ZipFile(package) as archive:
        info = [name for name in archive.namelist() if re.fullmatch(r'Payload/[^/]+\.app/Info.plist', name)]
        require(len(info) == 1, 'Expected one iOS app.')
        metadata = plistlib.loads(archive.read(info[0]))
        require(metadata.get('CFBundleIdentifier') == BUNDLE, 'Unexpected iOS application identifier.')
        require(metadata.get('CFBundleVersion') == build, 'Unexpected iOS build number.')


def record(output, platform, build, files):
    # Hand the artifact uploader a new directory, never a previous run's leftovers.
    output.mkdir(exist_ok=False, parents=True)
    digests = {}
    for source in files:
        target = output / source.name
        if target.resolve() != source.resolve():
            shutil.copyfile(source, target)
        with target.open('rb') as stream:
            digest = hashlib.sha256()
            for block in iter(lambda: stream.read(1024 * 1024), b''):
                digest.update(block)
        digests[target.name] = digest.hexdigest()
    manifest = dict(platform=platform, commit=os.environ.get('GITHUB_SHA'), build=build, sha256=digests)
    (output / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n', encoding='utf8')


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('action', choices=['check', 'android', 'ios'])
    parser.add_argument('build', type=number)
    args = parser.parse_args()
    if args.action == 'check':
        return
    if args.action == 'android':
        package = existing_one(Path('build/Android'), '*.aab')
        verify_android(package, os.environ['ANDROID_UPLOAD_SHA256'])
        verify_android_identity(package, args.build, os.environ['BUNDLETOOL_JAR'])
        files = [package]
    else:
        package = existing_one(Path('build/export'), '*.ipa')
        check_ios_contents(package, args.build)
        symbols = Path('build/dSYMs.zip')
        with ZipFile(symbols) as archive:
            require(any('/DWARF/UnityFramework' in item and archive.getinfo(item).file_size
                        for item in archive.namelist()), 'Missing UnityFramework dSYM.')
        files = [package, symbols]
    record(Path('build/candidate'), args.action, args.build, files)


if __name__ == '__main__':
    try:
        main()
    except (OSError, ValueError, subprocess.CalledProcessError) as error:
        print(f'Candidate rejected. {error}', file=sys.stderr)
        sys.exit(1)
