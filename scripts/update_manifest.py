#!/usr/bin/env python3
"""Add a released version to manifest.json (newest first). Usage: update_manifest.py VERSION ZIP URL CHANGELOG_FILE"""
import datetime, hashlib, json, re, sys  # noqa: E401

version, zip_path, url, changelog_file = sys.argv[1:5]
with open("build.yaml", encoding="utf-8") as f:
    target_abi = re.search(r'^targetAbi:\s*"?([^"\n]+)"?', f.read(), re.M).group(1).strip()
with open(zip_path, "rb") as f:
    checksum = hashlib.md5(f.read()).hexdigest()
with open(changelog_file, encoding="utf-8") as f:
    changelog = f.read().strip() or f"Version {version}"
with open("manifest.json", encoding="utf-8") as f:
    manifest = json.load(f)

entry = {
    "version": version,
    "changelog": changelog,
    "targetAbi": target_abi,
    "sourceUrl": url,
    "checksum": checksum,
    "timestamp": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
}
plugin = manifest[0]
plugin["versions"] = [entry] + [v for v in plugin["versions"] if v["version"] != version]
with open("manifest.json", "w", encoding="utf-8") as f:
    json.dump(manifest, f, indent=2, ensure_ascii=False)
    f.write("\n")
print(f"manifest.json: {version} md5={checksum}")
