# The wiki's pages

These files are the pages of the repository's GitHub wiki (`<repository>.wiki.git`), kept here so they change with the
code they describe. One file is one page; the page's name is the file name without its extension (`New-since-1.1.3.md` is
the page "New since 1.1.3"). `1.1.3.asciidoc` is the page of the 1.1.3 release, as on randoom13/FastBindings' wiki.

To publish: create the wiki's first page on GitHub once (Wiki → Create the first page), then
```
git clone https://github.com/Allbeedo/FastBindings.wiki.git
cp docs/wiki/*.md docs/wiki/*.asciidoc FastBindings.wiki/ && rm FastBindings.wiki/README.md
cd FastBindings.wiki && git add -A && git commit -m "FastBindings: new since 1.1.3, a page per platform" && git push
```
