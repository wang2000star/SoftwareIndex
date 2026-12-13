"use strict";

const test = require("node:test");
const assert = require("node:assert/strict");
const AppSearch = require("../wwwroot/search.js");

function indexed(name, fields = {}, genres = []) {
  const app = { name, ...fields };
  return { ...app, _search: AppSearch.index(app, genres) };
}

function find(query, apps) {
  return AppSearch.search(apps, query, new Intl.Collator("zh-CN"), app => Boolean(app.favorite));
}

const bcut = indexed("必剪", {
  pinyin: "bijian", initials: "bj", aliases: ["Bcut", "必剪"],
  searchPurposeTerms: ["剪辑", "视频剪辑", "jianji", "video editor", "video editing"],
});

test("matches names, full-width Latin aliases, pinyin, initials and purpose terms", () => {
  for (const query of ["必剪", "ＢＣＵＴ", "bi jian", "bj", "jianji", "视频剪辑", "VIDEO Editing"]) {
    assert.deepEqual(find(query, [bcut]), { apps: [bcut], approximate: false });
  }
});

test("normalization preserves meaningful code editor and language symbols", () => {
  const notepad = indexed("Notepad");
  const editor = indexed("Notepad++", { aliases: ["C++"] });
  const compiler = indexed("C# Compiler");
  assert.deepEqual(find("notepad++", [notepad, editor]).apps, [editor]);
  assert.deepEqual(find("C++", [editor, compiler]).apps, [editor]);
  assert.deepEqual(find("c#", [editor, compiler]).apps, [compiler]);
});

test("separate fields never form a fake search result or mask a real typo", () => {
  const other = indexed("X剪", { publisher: "缉Y", searchKey: "x剪 缉y" });
  assert.equal(find("habe", [indexed("Alpha", { aliases: ["Beta"] })]).apps.length, 0);
  const result = find("剪缉", [other, bcut]);
  assert.equal(result.approximate, true);
  assert.equal(result.apps[0], bcut);
});

test("typos can be combined with an exact term belonging to the same app", () => {
  const other = indexed("Orchid", { searchPurposeTerms: ["剪辑"] });
  for (const query of ["必剪 剪缉", "剪缉 Bcut", "bijian vidoe", "video edtor"]) {
    const result = find(query, [bcut, other]);
    assert.deepEqual(result, { apps: [bcut], approximate: true });
  }
  assert.deepEqual(find("剪辑 不存在", [bcut, other]).apps, []);
});

test("exact names outrank aliases and descriptions and hide approximate matches", () => {
  const exact = indexed("Chrome");
  const description = indexed("Alpha", { description: "Works with Chrome", favorite: true });
  const alias = indexed("Web tool", { aliases: ["chrome"] });
  const similar = indexed("Chorme");
  assert.deepEqual(find("chrome", [description, alias, exact, similar]).apps, [exact, alias, description]);
  assert.deepEqual(find("chorme", [exact]), { apps: [exact], approximate: true });
});

test("genre terms are searchable in both languages", () => {
  const game = indexed("Hearthstone", {}, ["card", "卡牌", "Card games"]);
  for (const query of ["卡牌", "Card games", "card hearth"]) {
    assert.deepEqual(find(query, [game]).apps, [game]);
  }
});

test("single characters, punctuation and oversized queries do not trigger fuzzy matching", () => {
  assert.deepEqual(find("a", [bcut]), { apps: [bcut], approximate: false });
  for (const query of ["z", "qz", "#", "...", "🙂", "x".repeat(2000)]) {
    assert.deepEqual(find(query, [bcut]), { apps: [], approximate: false });
  }
});
