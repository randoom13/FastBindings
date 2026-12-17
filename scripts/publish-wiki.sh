#!/usr/bin/env bash
# Publishes docs/wiki as the repository's GitHub wiki: the wiki gets exactly the pages in docs/wiki (README.md is not a
# page), so a page deleted there goes from the wiki too.
# usage: scripts/publish-wiki.sh [commit message]   with GH_TOKEN and GITHUB_REPOSITORY (owner/name) set
# (WIKI_URL, if set, is cloned instead of the repository's wiki: to try it on a copy)
set -euo pipefail
message=${1:-"Wiki: docs/wiki"}
url=${WIKI_URL:-"https://x-access-token:${GH_TOKEN:?}@github.com/${GITHUB_REPOSITORY:?}.wiki.git"}
pages=$(cd "$(dirname "$0")/../docs/wiki" && pwd)
wiki=$(mktemp -d)
trap 'rm -rf "$wiki"' EXIT

git clone -q "$url" "$wiki"
find "$wiki" -mindepth 1 -maxdepth 1 ! -name .git -exec rm -rf {} +
cp -R "$pages"/. "$wiki"/
rm -f "$wiki/README.md"

cd "$wiki"
git add -A
if git diff --cached --quiet; then
  echo "the wiki already has these pages"
  exit 0
fi
git -c user.name="github-actions[bot]" -c user.email="41898282+github-actions[bot]@users.noreply.github.com" \
  commit -q -m "$message"
git show --stat --format="published: %s" HEAD
git push -q origin HEAD
