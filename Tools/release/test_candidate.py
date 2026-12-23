import json
from pathlib import Path
import plistlib
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch
from zipfile import ZipFile

import candidate


class CandidateTests(unittest.TestCase):
    def setUp(self):
        directory = TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)

    def test_build_number(self):
        self.assertEqual('42', candidate.number('42'))
        for value in ('', '0', '01', '-5', '2.1', '1; command', '2100000001'):
            with self.subTest(value=value), self.assertRaises(ValueError):
                candidate.number(value)

    def bundle(self, with_symbols=True):
        path = self.root / 'test.aab'
        with ZipFile(path, 'w') as archive:
            for entry in ['BundleConfig.pb', 'base/manifest/AndroidManifest.xml',
                          'base/lib/arm64-v8a/libil2cpp.so', 'base/lib/arm64-v8a/libunity.so']:
                archive.writestr(entry, b'fixture')
            if with_symbols:
                archive.writestr('BUNDLE-METADATA/com.android.tools.build.debugsymbols/arm64-v8a/libil2cpp.so.sym',
                                 b'symbols')
        return path

    def test_missing_symbols_and_ambiguous_package_fail(self):
        with self.assertRaisesRegex(ValueError, 'symbols'):
            candidate.check_android_contents(self.bundle(False))
        (self.root / 'other.aab').touch()
        with self.assertRaisesRegex(ValueError, 'exactly one'):
            candidate.existing_one(self.root, '*.aab')

    def test_signer_output_must_match_configuration(self):
        bundle = self.bundle()
        cert = 'SHA256: ' + ':'.join(['AB'] * 32)
        for message, fingerprint in [('jar is unsigned.', 'AB' * 32),
                                     ('jar verified. Contains unsigned entries', 'AB' * 32),
                                     ('jar verified.', 'CD' * 32)]:
            with self.subTest(message=message), patch('subprocess.check_output', side_effect=[message, cert]):
                with self.assertRaises(ValueError):
                    candidate.verify_android(bundle, fingerprint)
        with patch('subprocess.check_output', side_effect=['jar verified.', cert]):
            candidate.verify_android(bundle, 'ab' * 32)

    def test_manifest_must_match_before_recording_candidate(self):
        manifest = ('<manifest xmlns:android="http://schemas.android.com/apk/res/android" '
                    'package="{}" android:versionCode="{}"/>')
        for app, code in [('wrong.app', '42'), (candidate.BUNDLE, '43')]:
            with patch('subprocess.check_output', return_value=manifest.format(app, code)):
                with self.assertRaises(ValueError):
                    candidate.verify_android_identity(self.bundle(), '42', 'tool.jar')
        with patch('subprocess.check_output', return_value=manifest.format(candidate.BUNDLE, '42')):
            candidate.verify_android_identity(self.bundle(), '42', 'tool.jar')

    def test_ios_identity_and_build(self):
        package = self.root / 'test.ipa'
        for identifier in ['other.app', candidate.BUNDLE]:
            with ZipFile(package, 'w') as archive:
                info = dict(CFBundleIdentifier=identifier, CFBundleVersion='42')
                archive.writestr('Payload/Beatitude.app/Info.plist', plistlib.dumps(info, fmt=plistlib.FMT_BINARY))
            with self.assertRaises(ValueError):
                candidate.check_ios_contents(package, '41')
            if identifier != candidate.BUNDLE:
                with self.assertRaises(ValueError):
                    candidate.check_ios_contents(package, '42')
        candidate.check_ios_contents(package, '42')

    def test_manifest_includes_only_explicit_files(self):
        output = self.root / 'candidate'
        bundle = self.bundle()
        (self.root / 'not-a-release-file').touch()
        candidate.record(output, 'android', '123', [bundle])
        manifest = json.loads((output / 'manifest.json').read_text())
        self.assertEqual(['test.aab'], list(manifest['sha256']))
        self.assertEqual(bundle.read_bytes(), (output / 'test.aab').read_bytes())
        self.assertEqual(2, len(list(output.iterdir())))
        with self.assertRaises(FileExistsError):
            candidate.record(output, 'android', '124', [bundle])
