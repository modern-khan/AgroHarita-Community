"""Heuristic secret/path audit of all locally fetched Git refs. Never print matched values."""
import hashlib
import re
import subprocess
import sys

def git(*args):
    return subprocess.check_output(["git", *args])

FORBIDDEN = re.compile(r"(^|/)(\.env(?:\.[^/]*)?|raw|local-data|bin|obj|dist)(/|$)|\.(?:agroparsel(?:\.[^/]*)?|pfx|p12|pem|key|bin|tif|tiff|vrt|geojson|gpkg|zip|gz|sqlite3?|db|csv)$", re.I)
PATTERNS = [
    ("private key", re.compile(rb"-----BEGIN (?:RSA |EC |OPENSSH |DSA |ENCRYPTED )?PRIVATE KEY-----")),
    ("GitHub token", re.compile(rb"\b(?:gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{50,})\b")),
    ("AWS key", re.compile(rb"\b(?:AKIA|ASIA)[A-Z0-9]{16}\b")),
    ("API token", re.compile(rb"\b(?:sk-(?:proj-)?[A-Za-z0-9_-]{24,}|AIza[A-Za-z0-9_-]{35})\b")),
    ("credential in URL", re.compile(rb"https?://[^\s/:@]{1,100}:[^\s/@]{4,100}@[^\s/]+")),
]
def matches(data):
    return [name for name, pattern in PATTERNS if pattern.search(data)]

def main():
    # The only redistribution-reviewed archives. Pin both bytes and path, including old refs.
    approved={
        "open-data/dagyaka.zip":"190f624f8d08e7501d8a1ad52196d4f86bc8f135ee6e24d9bd3bb2a7d8464119",
        "open-data/buildings.zip":"cb22f34e41dd5d7a0eba8ba83ff3599b8bfd458a8517889f6d4eddb252b8331e",
    }
    reviewed=set()
    commits=git("rev-list","--all").decode().splitlines()
    if not commits:raise SystemExit("No history fetched")
    if git("rev-parse","--is-shallow-repository").strip()==b"true":
        raise SystemExit("Full history required")
    checked=set();findings=set()
    for commit in commits:
        for item in git("ls-tree","-rlz",commit).split(b"\0"):
            if not item:continue
            meta,path=item.split(b"\t",1)
            mode,kind,sha,size=meta.decode().split()
            name=path.decode("utf-8","replace")
            if kind!="blob":continue
            if name in approved and mode=="100644":
                if (name,sha) not in reviewed:
                    if int(size)>50_000_000 or hashlib.sha256(git("cat-file","blob",sha)).hexdigest()!=approved[name]:
                        findings.add((name,"unreviewed data archive"))
                    reviewed.add((name,sha))
                continue
            if FORBIDDEN.search(name) or mode=="120000":
                findings.add((name,"sensitive path or symlink"))
            if sha in checked:continue
            checked.add(sha)
            if int(size)>2_000_000:
                findings.add((name,"large blob: inspect manually"));continue
            raw=git("cat-file","blob",sha)
            for category in matches(raw):findings.add((name,category))
    for path,category in sorted(findings):
        print("REVIEW",repr(path),category)
    print("History:",len(commits),"commits;",len(checked),"unique blobs;",len(findings),"findings.")
    return bool(findings)

if __name__=="__main__":
    sys.exit(main())
