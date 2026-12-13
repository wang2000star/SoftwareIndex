"use strict";

const test = require("node:test");
const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const { resolve } = require("node:path");

const read = name => readFileSync(resolve(__dirname, "..", name), "utf8");
const version = read("SoftwareIndex.csproj").match(/<Version>([^<]+)<\/Version>/)[1];

test("release tag and latest changelog entry match the project", () => {
  if (process.env.GITHUB_REF_TYPE === "tag") {
    assert.equal(process.env.GITHUB_REF_NAME, "v" + version);
  }
  assert.equal(read("CHANGELOG.md").match(/^## (\S+)/m)[1], version);
});

// Prerelease builds leave the public download links on the stable channel.
for (const page of ["index.html", "en/index.html"]) {
  test("download version and links match the stable release in " + page, { skip: version.includes("-") }, () => {
    const html = read("download-site/" + page);
    assert.ok(html.includes('<p class="version"><span>v' + version + '</span>'));
    const base = new URL("https://wfz521.com/softwareindex/");
    const local = new URL("download/v" + version + "/", base);
    const github = "https://github.com/wang2000star/SoftwareIndex/releases/download/v" + version + "/";
    const expected = [local + "SHA256SUMS.txt"];
    for (const suffix of ["setup.exe", "portable.zip"]) {
      const file = "SoftwareIndex-" + version + "-win-x64-" + suffix;
      expected.push(local + file, github + file);
    }
    const links = [...html.matchAll(/href="([^"]+)"/g)]
      .map(match => new URL(match[1], new URL(page, base)).href)
      .filter(url => /\.(exe|zip)$|\/SHA256SUMS\.txt$/.test(url));
    assert.deepEqual([...new Set(links)].sort(), expected.sort());
  });
}
