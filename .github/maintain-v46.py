"""One-time update of the published V4.6 source snapshot and its download list."""

import hashlib
import io
import json
import os
import subprocess
import urllib.request
import zipfile

REPO = "Dirtyx686/BarX"
TAG = "v0.9.4.6-beta"
OLD = "e8b939fb5743bfffb889aeaf4714bf0e8374c28f"
RELEASE_ID = 481818976
EXE = "BarX-Beta-V4.6-Setup.exe"
SOURCE = "BarX-Beta-V4.6-Quellcode.zip"
SUMS = "SHA256SUMS.txt"
EXE_HASH = "5d79a0303dac4922af4db63f939090a9bc3738278bf1e86d80451279ec689618"
SOURCE_HASH = "64d2fd67fe9dd2cccaaa834be5b52161bbf7a4b10959cd390535e8c48bdab31a"
RUN_ARTIFACTS = {
    49313666156: 16763414039,
    49314299196: 16765921151,
    49314637659: 16765257502,
    49315356357: 16769045012,
}
RELEASE = f"releases/{RELEASE_ID}"
INSTALLER_URL = f"https://github.com/{REPO}/releases/download/{TAG}/{EXE}"
MANIFEST = f"{EXE_HASH}  {EXE}\n".encode("ascii")


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def git(*args):
    return subprocess.check_output(["git", *args])


def api(path, method="GET", data=None, binary=False, release_download=False):
    cmd = ["gh", "api", "--method", method, f"repos/{REPO}/{path}"]
    # Release assets need an octet-stream request. The Actions ZIP endpoint
    # expects the default JSON Accept header before redirecting to its blob.
    if release_download:
        cmd += ["-H", "Accept: application/octet-stream"]
    if data is not None:
        cmd += ["--input", "-"]
    result = subprocess.check_output(cmd, input=json.dumps(data).encode() if data is not None else None)
    return result if binary or not result else json.loads(result)


def tag_commit():
    ref = api(f"git/ref/tags/{TAG}")
    require(ref["ref"] == f"refs/tags/{TAG}" and ref["object"]["type"] == "commit", "Unexpected tag type")
    return ref["object"]["sha"]


def target_revision():
    # Pin manual retries to the public distribution commit, even if main has since advanced.
    candidates = git("log", "--first-parent", "--diff-filter=A", "--format=%H", f"{OLD}..HEAD",
                     "--", ".github/maintain-v46.py").decode().splitlines()
    require(len(candidates) == 1, "Expected one V4.6 distribution commit on main")
    target = candidates[0]
    git("merge-base", "--is-ancestor", OLD, target)
    paths = git("ls-tree", "-r", "--name-only", "-z", target).decode().split("\0")
    require(not any(p.startswith(("Windows/", "Ubuntu/BarX/Quellcode/")) for p in paths),
            "Windows source directory is still in the release tree")
    for path in ("Ubuntu/BarX/Linux/BarX.dll", "Ubuntu/install.sh", "docs/images/cover-en.png",
                 "docs/images/v46-midi-en.png", "docs/images/v46-piano-en.png"):
        require(path in paths and int(git("cat-file", "-s", f"{target}:{path}")) > 0, f"Missing {path}")
    return target


def checked_release():
    release = api(RELEASE)
    require(release["id"] == RELEASE_ID and release["tag_name"] == TAG and not release["draft"]
            and release["prerelease"] and release["immutable"] is False, "Unexpected V4.6 release")
    assets = {asset["name"]: asset for asset in release["assets"]}
    exe = assets[EXE]
    require(exe["id"] == 880211640 and exe["browser_download_url"] == INSTALLER_URL
            and exe["state"] == "uploaded" and exe["digest"] == "sha256:" + EXE_HASH,
            "Published installer identity changed")
    if SOURCE in assets:
        source = assets[SOURCE]
        require(source["id"] == 880211635 and source["digest"] == "sha256:" + SOURCE_HASH,
                "Unexpected Windows source asset")
    return release["body"], assets


def old_artifacts():
    remove = []
    for run_id, expected_id in RUN_ARTIFACTS.items():
        result = api(f"actions/runs/{run_id}/artifacts?name=BarX-Windows-release&per_page=100")
        require(result["total_count"] == len(result["artifacts"]), "Incomplete workflow artifact list")
        for artifact in result["artifacts"]:
            require(artifact["id"] == expected_id and artifact["name"] == "BarX-Windows-release"
                    and artifact["workflow_run"]["id"] == run_id, "Unexpected Windows build artifact")
            if not artifact["expired"]:
                payload = api(f"actions/artifacts/{expected_id}/zip", binary=True)
                with zipfile.ZipFile(io.BytesIO(payload)) as archive:
                    require(set(archive.namelist()) == {EXE, SUMS, SOURCE}, "Unexpected Windows artifact files")
            remove.append(expected_id)
    return remove


def update_manifest(existing):
    digest = "sha256:" + hashlib.sha256(MANIFEST).hexdigest()
    if existing is not None:
        if existing["digest"] == digest and existing["state"] == "uploaded":
            return
        original = (existing["id"] == 880211639 and existing["digest"] ==
                    "sha256:b94e72148381ec6a4f72901ca6f7a59cdd3641f753a30131cc72542674a44c92")
        # GitHub can leave a zero-byte starter asset after an interrupted upload.
        unfinished = (existing["state"] == "starter" and existing["size"] == 0 and
                      existing["uploader"]["login"] == "github-actions[bot]")
        require(original or unfinished, "Unexpected checksum asset")
        api(f"releases/assets/{existing['id']}", "DELETE")
    # An interrupted replacement resumes here using the same download filename and release ID.
    request = urllib.request.Request(f"https://uploads.github.com/repos/{REPO}/{RELEASE}/assets?name={SUMS}",
                                     data=MANIFEST, method="POST", headers={
                                         "Authorization": "Bearer " + os.environ["GH_TOKEN"],
                                         "Content-Type": "text/plain", "User-Agent": "BarX-V46"})
    with urllib.request.urlopen(request, timeout=60) as response:
        require(json.load(response)["digest"] == digest, "Uploaded checksum file differs")


def main():
    require(os.environ["GITHUB_REPOSITORY"] == REPO and os.environ["GITHUB_REF"] == "refs/heads/main",
            "Run on the BarX main branch")
    target = target_revision()
    current = tag_commit()
    require(current in (OLD, target), "V4.6 tag moved to an unexpected commit")
    body, assets = checked_release()
    if current == target and SOURCE not in assets:
        print("V4.6 distribution update already completed.")
        return
    notes = git("show", f"{target}:docs/releases/v4.6.md").decode()
    require(INSTALLER_URL in notes and SOURCE not in notes, "Release notes must link to the published installer")
    installer = api(f"releases/assets/{assets[EXE]['id']}", binary=True, release_download=True)
    require(hashlib.sha256(installer).hexdigest() == EXE_HASH, "Downloaded installer hash differs")
    previous_artifacts = old_artifacts()
    update_manifest(assets.get(SUMS))
    if body.strip() != notes.strip():
        api(RELEASE, "PATCH", {"body": notes})
    for artifact_id in previous_artifacts:
        api(f"actions/artifacts/{artifact_id}", "DELETE")
    current = tag_commit()
    require(current in (OLD, target), "V4.6 tag changed during maintenance")
    if current == OLD:
        api(f"git/refs/tags/{TAG}", "PATCH", {"sha": target, "force": False})
    require(tag_commit() == target, "Unexpected updated V4.6 tag")
    # Removing the source asset last keeps every interrupted update retryable.
    if SOURCE in assets:
        api(f"releases/assets/{assets[SOURCE]['id']}", "DELETE")
    body, assets = checked_release()
    require(SOURCE not in assets and body.strip() == notes.strip() and
            assets[SUMS]["digest"] == "sha256:" + hashlib.sha256(MANIFEST).hexdigest(), "Incomplete V4.6 update")
    print(f"Updated release {RELEASE_ID} at {target}. Published Windows installer SHA256: {EXE_HASH}.")


if __name__ == "__main__":
    main()
