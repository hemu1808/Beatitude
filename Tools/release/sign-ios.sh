#!/usr/bin/env bash
# Run on a fresh GitHub-hosted macOS runner. Export locally, never upload to a store.
set -euo pipefail
umask 077
: "${IOS_CERTIFICATE_BASE64:?Missing distribution certificate}"
: "${IOS_CERTIFICATE_PASSWORD:?Missing certificate password}"
: "${IOS_PROFILE_BASE64:?Missing distribution profile}"
: "${IOS_TEAM_ID:?Missing team ID}"
: "${RUNNER_TEMP:?Expected a temporary runner directory}"
python3 Tools/release/candidate.py check "$BUILD_NUMBER"
work=$(mktemp -d "$RUNNER_TEMP/beatitude.XXXXXXXX")
keychain="$work/candidate.keychain-db"
profile=''
cleanup() {
  security delete-keychain "$keychain" >/dev/null 2>&1 || true
  if [[ -n "$profile" ]]; then rm -f "$profile"; fi
  rm -f "$work/sign.p12" "$work/profile.mobileprovision" "$work/profile.plist"
}
trap cleanup EXIT
printf '%s' "$IOS_PROFILE_BASE64" | base64 -D > "$work/profile.mobileprovision"
printf '%s' "$IOS_CERTIFICATE_BASE64" | base64 -D > "$work/sign.p12"
security cms -D -i "$work/profile.mobileprovision" > "$work/profile.plist"
uuid=$(python3 - "$work" <<'PY'
import datetime, os, pathlib, plistlib, re, sys
root = pathlib.Path(sys.argv[1])
profile = plistlib.loads((root / 'profile.plist').read_bytes())
team = os.environ['IOS_TEAM_ID']
bundle = 'com.hemu1808.beatitude'
uuid = profile['UUID']
if (not re.fullmatch(r'[A-Fa-f0-9-]{36}', uuid) or team not in profile['TeamIdentifier']
        or profile['ExpirationDate'] <= datetime.datetime.now(datetime.timezone.utc).replace(tzinfo=None)
        or profile['Entitlements']['application-identifier'] != team + '.' + bundle
        or profile['Entitlements'].get('get-task-allow') or 'ProvisionedDevices' in profile
        or profile.get('ProvisionsAllDevices')):
    sys.exit('Expected an unexpired App Store profile for Beatitude and the selected team.')
options = dict(method='app-store-connect', destination='export', teamID=team, signingStyle='manual',
               signingCertificate='Apple Distribution', provisioningProfiles={bundle: uuid},
               manageAppVersionAndBuildNumber=False, uploadSymbols=False)
(root / 'ExportOptions.plist').write_bytes(plistlib.dumps(options))
print(uuid)
PY
)
password=$(openssl rand -hex 24)
security create-keychain -p "$password" "$keychain"
security set-keychain-settings -lut 7200 "$keychain"
security unlock-keychain -p "$password" "$keychain"
security import "$work/sign.p12" -P "$IOS_CERTIFICATE_PASSWORD" -t cert -f pkcs12 -k "$keychain" -T /usr/bin/codesign -T /usr/bin/security
unset IOS_CERTIFICATE_PASSWORD IOS_CERTIFICATE_BASE64 IOS_PROFILE_BASE64
security set-key-partition-list -S apple-tool:,apple: -k "$password" "$keychain" >/dev/null
security list-keychains -d user -s "$keychain"
unset password
profiles="$HOME/Library/Developer/Xcode/UserData/Provisioning Profiles"
mkdir -p "$profiles"
[[ ! -e "$profiles/$uuid.mobileprovision" ]]
profile="$profiles/$uuid.mobileprovision"
cp "$work/profile.mobileprovision" "$profile"
export PROFILE_UUID="$uuid"
mkdir -p build/xcode
tar -xzf UnityXcode.tar.gz -C build/xcode
project=$(python3 -c "from pathlib import Path; (project,) = Path('build/xcode').rglob('Unity-iPhone.xcodeproj'); print(project)")
[[ -n "$project" ]]
# Restrict manual provisioning to the app target. Frameworks have no provisioning profile.
ruby -rxcodeproj - "$project" <<'RUBY'
project = Xcodeproj::Project.open(ARGV.fetch(0))
app = project.targets.find { |t| t.name == 'Unity-iPhone' } or abort 'Missing Unity-iPhone target'
app.build_configurations.each do |config|
  settings = config.build_settings
  settings['CODE_SIGN_STYLE'] = 'Manual'
  settings['DEVELOPMENT_TEAM'] = ENV.fetch('IOS_TEAM_ID')
  settings['CODE_SIGN_IDENTITY[sdk=iphoneos*]'] = 'Apple Distribution'
  settings['PROVISIONING_PROFILE_SPECIFIER'] = ENV.fetch('PROFILE_UUID')
  settings['CURRENT_PROJECT_VERSION'] = ENV.fetch('BUILD_NUMBER')
end
project.targets.each do |target|
  next unless target.name == 'UnityFramework'
  target.build_configurations.each do |config|
    config.build_settings['CODE_SIGNING_ALLOWED'] = 'NO'
  end
end
project.save
RUBY
/usr/libexec/PlistBuddy -c "Set :CFBundleVersion $BUILD_NUMBER" "$(dirname "$project")/Info.plist"
archive="$PWD/build/Beatitude.xcarchive"
xcodebuild -project "$project" -scheme Unity-iPhone -configuration Release -destination 'generic/platform=iOS' \
  -archivePath "$archive" DEBUG_INFORMATION_FORMAT=dwarf-with-dsym archive
xcodebuild -exportArchive -archivePath "$archive" -exportOptionsPlist "$work/ExportOptions.plist" \
  -exportPath "$PWD/build/export"
ditto -c -k --keepParent "$archive/dSYMs" build/dSYMs.zip
ditto -x -k build/export/*.ipa "$work/unpacked"
codesign --verify --deep --strict "$work"/unpacked/Payload/*.app
python3 Tools/release/candidate.py ios "$BUILD_NUMBER"
