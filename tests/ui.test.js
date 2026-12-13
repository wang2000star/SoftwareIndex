"use strict";

// Exercise the shipped HTML and its WebView message contract using a local browser.
// No application is launched and no Windows user settings are read or written.
const { chromium } = require("playwright");
const { test } = require("node:test");
const assert = require("node:assert/strict");
const { pathToFileURL } = require("node:url");
const path = require("node:path");

for (const language of ["zh-CN", "en-US"]) {
  test("review, search and keyboard interactions in " + language, async () => {
    const browser = await chromium.launch({ channel: "msedge", headless: true });
    try {
      const zh = language === "zh-CN";
      const page = await browser.newPage({ locale: language, viewport: { width: 1080, height: 700 } });
      page.setDefaultTimeout(4000);
      const errors = [];
      page.on("pageerror", error => errors.push(error.message));
      await page.addInitScript((language) => {
        let message;
        const send = data => message({ data: structuredClone(data) });
        window.actions = [];
        const apps = [
          { id: "a", name: "Orchid & Co.", version: "1.0.3", category: "other", categoryReviewReason: "insufficient" },
          { id: "b", name: "Research Browser", category: "network", categoryReviewReason: "keywords" },
          { id: "c", name: "My application", category: "study", categoryReviewReason: "insufficient" },
          { id: "d", name: "必剪", category: "design", aliases: ["Bcut"], searchPurposeTerms: ["剪辑", "jianji"] },
          { id: "e", name: "Hearthstone", category: "game", gameGenres: ["card"] },
        ];
        const categories = [
          ["network", "网络工具", "Networking"], ["study", "学习教育", "Education & research"],
          ["design", "设计创作", "Design"], ["other", "其他", "Other"], ["game", "游戏娱乐", "Games"],
        ].map(([id, name, englishName]) => ({ id, name, englishName, description: name, englishDescription: englishName }));
        const settings = { categoryOverrides: { c: "study" }, language };
        const gameGenres = [{ id: "card", name: "卡牌", englishName: "Card games" }];
        const state = { type: "state", apps, categories, gameGenres, settings, language, appVersion: "1.0.5-preview.1" };
        window.chrome.webview = {
          addEventListener: (event, listener) => { if (event === "message") message = listener; },
          postMessage: action => {
            window.actions.push(action);
            if (action.action === "ready") send(state);
            if (action.action === "setCategory") {
              const app = apps.find(item => item.id === action.id);
              const category = action.category === "auto" ? null : action.category;
              if (category) settings.categoryOverrides[app.id] = category;
              else delete settings.categoryOverrides[app.id];
              send({ type: "appUpdated", app: { ...app, category: category || app.category }, categoryOverride: category });
            }
            if (action.action === "rescan") send(state);
          },
        };
      }, language);
      await page.goto(pathToFileURL(path.resolve(__dirname, "../wwwroot/index.html")).href);
      const text = selector => page.locator(selector).textContent();
      const count = selector => page.locator(selector).count();
      const row = id => page.locator('.review-row[data-id="' + id + '"]');
      const search = page.locator("#searchInput");
      assert.deepEqual(errors, []);
      assert.equal(await text("#countReview"), "2");
      await page.click('[data-view="review"]');
      assert.equal(await count(".review-row"), 2);
      assert.equal(await text("#pageTitle"), zh ? "待确认" : "Needs review");
      assert.equal(await text(".review-row:first-child .app-name"), "Orchid & Co.");
      assert.ok(await page.locator(".review-list").evaluate(node => node.scrollWidth <= node.clientWidth));
      if (process.env.SOFTWAREINDEX_TEST_PREVIEW) {
        await page.screenshot({ path: path.join(process.env.SOFTWAREINDEX_TEST_PREVIEW, language + ".png") });
      }
      await row("a").locator(".review-select").selectOption("study");
      await page.click("#rescanBtn");
      assert.equal(await row("a").locator(".review-select").inputValue(), "study");
      await search.fill("必剪");
      assert.equal(await count(".review-row"), 0);
      await search.press("Escape");
      await row("a").locator(".confirm-category").click();
      assert.equal(await text("#countReview"), "1");
      assert.equal(await count(".review-row"), 1);
      assert.equal(await page.evaluate(() => document.activeElement.className), "review-select");
      assert.equal(await page.evaluate(() => window.actions.at(-1).category), "study");
      await page.locator(".toast button").click();
      assert.equal(await count(".review-row"), 2);
      assert.equal(await row("a").locator(".review-select").inputValue(), "other");
      await row("a").locator(".review-details").click();
      await page.waitForSelector("#detailCategory:focus");
      await page.keyboard.press("Escape");
      await page.waitForSelector("#detailDrawer", { state: "hidden" });
      await row("a").locator(".confirm-category").click();
      await row("b").locator(".confirm-category").press("Enter");
      assert.equal(await text("#countReview"), "0");
      assert.equal(await text("#emptyTitle"), zh ? "没有待确认的分类" : "No categories to review");
      await page.click("#emptyAction");
      await page.click('[data-category="game"]');
      await page.selectOption("#gameGenreSelect", "card");
      await search.fill("Bcut");
      assert.equal(await count(".app-card"), 0);
      await page.click('[data-view="all"]');
      await search.fill("剪缉");
      assert.equal(await text("#pageTitle"), zh ? "近似匹配" : "Similar matches");
      assert.equal(await text(".app-name"), "必剪");
      await search.dispatchEvent("keydown", { key: "Enter", isComposing: true });
      assert.equal(await page.locator("#detailDrawer").isHidden(), true);
      await search.press("Enter");
      await page.waitForSelector("#detailDrawer.is-open");
      await page.keyboard.press("Escape");
      await page.waitForSelector("#detailDrawer", { state: "hidden" });
      assert.equal(await search.inputValue(), "剪缉");
      await page.locator(".fav-btn").press("Enter");
      assert.equal(await page.evaluate(() => window.actions.at(-1).action), "favorite");
      assert.equal(await page.locator("#detailDrawer").isHidden(), true);
      assert.deepEqual(errors, []);
    } finally {
      await browser.close();
    }
  });
}
