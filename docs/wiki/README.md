# The wiki's pages

These files are the pages of the repository's GitHub wiki, kept here so they change with the code they describe. One file
is one page; the page's name is the file name without its extension (`1.2.0.md` is the page "1.2.0", `The-idea.asciidoc`
"The idea"). This README is not a page.

The wiki is a copy of this folder: `scripts/publish-wiki.sh` replaces every page with the ones here (a page deleted here
goes from the wiki too). Change the pages here, not on GitHub.

- **With a release:** the release workflow, run with *publish* ticked, publishes the wiki after the packages.
- **Alone:** Actions → *wiki* → *Run workflow*.
- Both use the workflow's own token. If the wiki refuses it, add a `WIKI_TOKEN` secret (a token that can push to the
  repository) and they use that.
