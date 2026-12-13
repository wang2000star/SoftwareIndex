/* 软件索引 — local WebView UI */
(() => {
  "use strict";

  const ICONS = {
    grid: '<rect x="3" y="3" width="7" height="7" rx="1.7"/><rect x="14" y="3" width="7" height="7" rx="1.7"/><rect x="3" y="14" width="7" height="7" rx="1.7"/><rect x="14" y="14" width="7" height="7" rx="1.7"/>',
    star: '<path d="M12 3.5l2.65 5.37 5.93.86-4.29 4.18 1.01 5.9L12 17l-5.3 2.81 1.01-5.9L3.42 9.73l5.93-.86L12 3.5z"/>',
    clock: '<circle cx="12" cy="12" r="8.6"/><path d="M12 7.4V12l3.1 2"/>',
    code: '<polyline points="16 18 22 12 16 6"/><polyline points="8 6 2 12 8 18"/>',
    sparkles: '<path d="M12 3l1.55 5.45L19 10l-5.45 1.55L12 17l-1.55-5.45L5 10l5.45-1.55L12 3z"/><path d="M18.5 16l.7 2.3 2.3.7-2.3.7-.7 2.3-.7-2.3-2.3-.7 2.3-.7.7-2.3z"/>',
    palette: '<path d="M12 3a9 9 0 100 18h1.15a1.9 1.9 0 001.3-3.25 1.7 1.7 0 011.25-2.9H18a3 3 0 003-3A9 9 0 0012 3z"/><circle cx="7.6" cy="10.2" r=".8" fill="currentColor" stroke="none"/><circle cx="10.4" cy="6.8" r=".8" fill="currentColor" stroke="none"/><circle cx="14.5" cy="7" r=".8" fill="currentColor" stroke="none"/>',
    file: '<path d="M6 3h8l4 4v14H6z"/><path d="M14 3v5h5"/><path d="M9 13h6M9 17h6"/>',
    play: '<circle cx="12" cy="12" r="9"/><path d="M10 8.7l5.2 3.3-5.2 3.3z" fill="currentColor" stroke="none"/>',
    gamepad: '<rect x="2.7" y="7" width="18.6" height="10" rx="5"/><path d="M7 10.2v3.6M5.2 12h3.6"/><circle cx="16.4" cy="10.5" r=".75" fill="currentColor" stroke="none"/><circle cx="18.2" cy="13.2" r=".75" fill="currentColor" stroke="none"/>',
    globe: '<circle cx="12" cy="12" r="9"/><path d="M3 12h18"/><path d="M12 3c2.45 2.4 3.75 5.4 3.75 9s-1.3 6.6-3.75 9c-2.45-2.4-3.75-5.4-3.75-9S9.55 5.4 12 3z"/>',
    message: '<path d="M4 5h16v11H9.5L4 20V5z"/><path d="M8 9h8M8 12h5"/>',
    download: '<path d="M12 3v12"/><path d="M7.5 10.5L12 15l4.5-4.5"/><path d="M4 20h16"/>',
    settings: '<path d="M4 7h9M18 7h2M4 17h2M10 17h10"/><circle cx="15" cy="7" r="2.1"/><circle cx="8" cy="17" r="2.1"/>',
    shield: '<path d="M12 3l7 3v5c0 4.5-2.8 7.8-7 10-4.2-2.2-7-5.5-7-10V6z"/><path d="M9 12l2 2 4-4"/>',
    book: '<path d="M4 5.5A2.5 2.5 0 016.5 3H20v18H6.5A2.5 2.5 0 004 18.5z"/><path d="M4 18.5A2.5 2.5 0 016.5 16H20"/>',
    cpu: '<rect x="7" y="7" width="10" height="10" rx="2"/><path d="M9 2v3M15 2v3M9 19v3M15 19v3M2 9h3M2 15h3M19 9h3M19 15h3"/>',
    box: '<path d="M3 7l9-4 9 4-9 4-9-4z"/><path d="M3 7v10l9 4 9-4V7"/><path d="M12 11v10"/>',
    search: '<circle cx="11" cy="11" r="7"/><path d="M16.4 16.4L21 21"/>',
    refresh: '<path d="M20 11a8 8 0 10-2.35 5.65"/><path d="M20 4v7h-7"/>',
    folder: '<path d="M3 6.5A1.5 1.5 0 014.5 5H9l2 2h8.5A1.5 1.5 0 0121 8.5v9A1.5 1.5 0 0119.5 19h-15A1.5 1.5 0 013 17.5z"/>',
    launch: '<path d="M14 4h6v6"/><path d="M20 4L10 14"/><path d="M20 14v5a1 1 0 01-1 1H5a1 1 0 01-1-1V5a1 1 0 011-1h5"/>',
    close: '<path d="M6 6l12 12M18 6L6 18"/>',
    chevron: '<polyline points="9 6 15 12 9 18"/>',
    copy: '<rect x="9" y="9" width="11" height="11" rx="2"/><path d="M5 15H4a1 1 0 01-1-1V4a1 1 0 011-1h10a1 1 0 011 1v1"/>',
    check: '<polyline points="4 12 9 17 20 6"/>',
    info: '<circle cx="12" cy="12" r="9"/><path d="M12 11v5M12 7.8h.01"/>',
    review: '<circle cx="12" cy="12" r="9"/><path d="M12 7.5v5M12 16h.01"/>',
    database: '<ellipse cx="12" cy="5.5" rx="8" ry="3.2"/><path d="M4 5.5v6c0 1.8 3.6 3.2 8 3.2s8-1.4 8-3.2v-6"/><path d="M4 11.5v6c0 1.8 3.6 3.2 8 3.2s8-1.4 8-3.2v-6"/>',
    lock: '<rect x="5" y="10" width="14" height="10" rx="2"/><path d="M8 10V7a4 4 0 018 0v3"/>',
    maximize: '<rect x="5" y="5" width="14" height="14" rx="1"/>',
    restore: '<rect x="7" y="4" width="12" height="12" rx="1"/><path d="M4 8v11h11"/>',
  };

  const CATEGORY_STYLE = {
    dev: { icon: "code", color: "#7c6cff" },
    ai: { icon: "sparkles", color: "#f472b6" },
    design: { icon: "palette", color: "#f59e0b" },
    office: { icon: "file", color: "#38bdf8" },
    media: { icon: "play", color: "#fb7185" },
    game: { icon: "gamepad", color: "#a3e635" },
    network: { icon: "globe", color: "#34d399" },
    chat: { icon: "message", color: "#22d3ee" },
    cloud: { icon: "download", color: "#60a5fa" },
    system: { icon: "settings", color: "#94a3b8" },
    security: { icon: "shield", color: "#f87171" },
    study: { icon: "book", color: "#c084fc" },
    hardware: { icon: "cpu", color: "#fbbf24" },
    other: { icon: "box", color: "#64748b" },
  };

  let language = navigator.language.toLowerCase().startsWith("zh") ? "zh-CN" : "en-US";
  let maximized = false;
  const t = (text, ...values) => localize(language, text, values);
  const appCount = (count) => t("{0} 个应用", count);

  const state = {
    apps: [],
    settings: { favorites: {}, categoryOverrides: {}, recent: [], sort: "name" },
    categories: [],
    gameGenres: new Map(),
    scanning: false,
    cachedAt: null,
    error: null,
    appVersion: "1.0.0",
    dataPath: "",
    portable: false,
  };

  const ui = {
    view: "all",
    category: "all",
    genre: "all",
    query: "",
    sort: localStorage.getItem("softindex.sort") || "name",
    selectedId: null,
    reviewChoices: new Map(),
  };

  let currentList = [];
  let approximateSearch = false;
  let progress = { percent: 0, message: null };
  let hasState = false;
  let lastErrorShown = "";
  let lastSettingsWarning = "";
  let drawerCloseTimer = 0;
  let detailClickTimer = 0;
  let emptyActionMode = "clear";

  const $ = (selector) => document.querySelector(selector);
  const appGrid = $("#appGrid");
  const emptyState = $("#emptyState");
  const categoryNav = $("#categoryNav");
  const gameGenreFilter = $("#gameGenreFilter");
  const gameGenreSelect = $("#gameGenreSelect");
  const searchInput = $("#searchInput");
  const searchClear = $("#searchClear");
  const sortSelect = $("#sortSelect");
  const languageSelect = $("#languageSelect");
  const detailDrawer = $("#detailDrawer");
  const detailContent = $("#detailContent");
  const drawerBackdrop = $("#drawerBackdrop");
  const initialScan = $("#initialScan");
  const scanStrip = $("#scanStrip");
  const aboutBackdrop = $("#aboutBackdrop");

  function icon(name, className = "") {
    const body = ICONS[name] || ICONS.box;
    return '<svg class="' + className + '" viewBox="0 0 24 24" aria-hidden="true">' + body + "</svg>";
  }

  function mountIcons(root = document) {
    root.querySelectorAll("[data-icon]").forEach((node) => {
      if (node.dataset.iconMounted === "1") return;
      node.innerHTML = icon(node.dataset.icon);
      node.dataset.iconMounted = "1";
    });
  }

  function escapeHtml(value) {
    return String(value ?? "")
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function firstChar(name) {
    const chars = Array.from(String(name || "?").trim());
    return chars.length ? chars[0].toUpperCase() : "?";
  }

  function categoryMeta(id) {
    const found = state.categories.find((item) => item.id === id) ||
      state.categories.find((item) => item.id === "other") ||
      { id: "other", name: "", description: "" };
    const style = CATEGORY_STYLE[found.id] || CATEGORY_STYLE.other;
    return { ...found, ...style };
  }

  function categoryName(id) {
    return categoryMeta(id).name;
  }

  function genreName(id) {
    const genre = state.gameGenres.get(id);
    return genre ? (language === "en-US" ? genre.englishName : genre.name) : t("未细分");
  }

  const categoryReviewReasons = new Map([
    ["publisher", "分类依据主要来自发布者名称，请核对软件用途。"],
    ["indirect", "分类依据来自安装路径或文件描述中的间接线索。"],
    ["gameHint", "本机记录显示它可能与游戏有关，具体用途还需要确认。"],
    ["conflictingMetadata", "软件描述指向多个分类，请确认最合适的一项。"],
    ["closeScores", "几个分类的关键词得分接近，请确认最合适的一项。"],
    ["keywords", "分类主要依据零散关键词，请核对软件用途。"],
    ["storeOnly", "只识别到商店应用来源，用途暂时无法确认。"],
    ["insufficient", "没有足够的线索判断软件用途。"],
  ]);

  function categoryReviewMessage(app) {
    if (state.settings.categoryOverrides[app.id]) return "";
    const reason = categoryReviewReasons.get(app.categoryReviewReason);
    return reason ? t(reason) : "";
  }

  function needsReview(app) {
    return !state.settings.categoryOverrides[app.id] && categoryReviewReasons.has(app.categoryReviewReason);
  }

  function favorites() {
    return state.settings && state.settings.favorites ? state.settings.favorites : {};
  }

  function isFavorite(app) {
    return Boolean(favorites()[app.id]);
  }

  function recentEntries() {
    const list = state.settings && Array.isArray(state.settings.recent) ? state.settings.recent : [];
    return list
      .slice()
      .sort((a, b) => new Date(b.usedAt || 0) - new Date(a.usedAt || 0));
  }

  function recentRank() {
    const ranks = new Map();
    recentEntries().forEach((item, index) => {
      if (!ranks.has(item.id)) ranks.set(item.id, index);
    });
    return ranks;
  }

  function normalizeApp(app) {
    app.aliases = Array.isArray(app.aliases) ? app.aliases : [];
    app.folderPath = app.folderPath || "";
    app.installPath = app.installPath || "";
    app.exePath = app.exePath || "";
    app.category = app.category || "other";
    app.categoryName = categoryName(app.category);
    app._genres = app.category === "game" && Array.isArray(app.gameGenres)
      ? app.gameGenres.filter((id) => state.gameGenres.has(id)) : [];
    if (app.category === "game" && !app._genres.length) app._genres = ["unclassified"];
    const genreTerms = app._genres.flatMap((id) => {
      const genre = state.gameGenres.get(id);
      return genre ? [id, genre.name, genre.englishName] : ["未细分", "unclassified"];
    });
    app._search = AppSearch.index(app, genreTerms);
    return app;
  }

  function appDescription(app) {
    const text = language === "en-US" ? app.englishDescription : app.description;
    return text || t("本机安装的应用程序。");
  }

  function applyState(next) {
    hasState = true;
    state.settings = next.settings || state.settings;
    state.settings.favorites = state.settings.favorites || {};
    state.settings.categoryOverrides = state.settings.categoryOverrides || {};
    state.settings.recent = Array.isArray(state.settings.recent) ? state.settings.recent : [];
    language = next.language === "en-US" ? "en-US" : "zh-CN";
    state.categories = (next.categories || []).map((category) => language === "en-US"
      ? { ...category, name: category.englishName, description: category.englishDescription }
      : category);
    state.gameGenres = new Map((next.gameGenres || []).map((genre) => [genre.id, genre]));
    state.apps = Array.isArray(next.apps) ? next.apps.map(normalizeApp) : [];
    const pending = new Set(state.apps.filter(needsReview).map(app => app.id));
    for (const id of ui.reviewChoices.keys()) {
      if (!pending.has(id)) ui.reviewChoices.delete(id);
    }
    languageSelect.value = state.settings.language || "system";
    renderLanguage();
    state.scanning = Boolean(next.scanning);
    state.cachedAt = next.cachedAt || null;
    state.error = next.error || null;
    state.appVersion = next.appVersion || state.appVersion;
    state.dataPath = next.dataPath || state.dataPath;
    state.portable = Boolean(next.portable);

    if (!state.scanning && state.apps.length > 0) progress = { percent: 100, message: null };

    if (ui.view === "category" && !state.categories.some((c) => c.id === ui.category)) {
      ui.view = "all";
      ui.category = "all";
    }

    if (ui.selectedId && !state.apps.some((app) => app.id === ui.selectedId)) {
      closeDetail();
    }

    renderAll();

    if (state.error && state.error !== lastErrorShown) {
      toast(state.error, "error");
    }
    lastErrorShown = state.error;

    const settingsWarning = next.settingsWarning || "";
    if (settingsWarning && settingsWarning !== lastSettingsWarning) {
      toast(settingsWarning, "error");
    }
    lastSettingsWarning = settingsWarning;
  }

  function renderLanguage() {
    document.documentElement.lang = language;
    document.title = t("软件索引");
    $("#brandSub").textContent = language === "en-US" ? "软件索引" : "SoftwareIndex";
    document.querySelectorAll("[data-i18n]").forEach(node => { node.textContent = t(node.dataset.i18n); });
    for (const attribute of ["title", "aria-label", "placeholder"]) {
      const key = "data-i18n-" + attribute;
      document.querySelectorAll("[" + key + "]").forEach(node => {
        node.setAttribute(attribute, t(node.getAttribute(key)));
      });
    }
    renderMaximizeButton();
  }

  function renderMaximizeButton() {
    const button = $("#maximizeBtn");
    button.innerHTML = icon(maximized ? "restore" : "maximize");
    button.title = t(maximized ? "还原" : "最大化");
    button.setAttribute("aria-label", button.title);
  }

  function renderAll() {
    renderSidebar();
    renderGameGenreFilter();
    renderList();
    updateScanUI();
    renderAboutData();
    if (ui.selectedId) renderDetail();
  }

  function renderSidebar() {
    const apps = state.apps;
    const favs = favorites();
    const recentIds = new Set(recentEntries().map((item) => item.id));
    const counts = {};
    state.categories.forEach((category) => { counts[category.id] = 0; });
    apps.forEach((app) => {
      counts[app.category] = (counts[app.category] || 0) + 1;
    });

    $("#countAll").textContent = String(apps.length);
    $("#countFavorites").textContent = String(apps.filter((app) => favs[app.id]).length);
    $("#countRecent").textContent = String(apps.filter((app) => recentIds.has(app.id)).length);
    const reviewCount = apps.filter(needsReview).length;
    $("#countReview").textContent = String(reviewCount);
    $("#countReview").classList.toggle("has-pending", reviewCount > 0);
    $("#categoryCount").textContent = String(state.categories.filter((c) => counts[c.id] > 0).length);

    categoryNav.innerHTML = state.categories.map((category) => {
      const style = CATEGORY_STYLE[category.id] || CATEGORY_STYLE.other;
      const count = counts[category.id] || 0;
      return (
        '<button class="nav-item category-item" data-category="' + escapeHtml(category.id) + '"' +
        ' style="--cat-color:' + style.color + '" title="' + escapeHtml(category.description) + '">' +
        '<span class="category-dot"></span>' +
        '<span class="nav-text">' + escapeHtml(category.name) + '</span>' +
        '<span class="nav-count">' + count + "</span>" +
        "</button>"
      );
    }).join("");

    document.querySelectorAll("[data-view]").forEach((node) => {
      node.classList.toggle("is-active", ui.view === node.dataset.view);
    });
    document.querySelectorAll("[data-category]").forEach((node) => {
      node.classList.toggle("is-active", ui.view === "category" && ui.category === node.dataset.category);
    });
  }

  function inGamesView() {
    return ui.view === "category" && ui.category === "game";
  }

  function renderGameGenreFilter() {
    gameGenreFilter.hidden = !inGamesView();
    if (gameGenreFilter.hidden) return;

    const counts = new Map();
    for (const app of state.apps) {
      for (const id of app._genres) counts.set(id, (counts.get(id) || 0) + 1);
    }
    const ids = [...state.gameGenres.keys(), "unclassified"].filter((id) => counts.has(id));
    if (!ids.includes(ui.genre)) ui.genre = "all";
    gameGenreSelect.innerHTML = '<option value="all">' + escapeHtml(t("全部类型")) + "</option>" +
      ids.map((id) => '<option value="' + escapeHtml(id) + '">' +
        escapeHtml(genreName(id)) + " (" + counts.get(id) + ")</option>").join("");
    gameGenreSelect.value = ui.genre;
  }

  function baseApps() {
    if (ui.view === "review") return state.apps.filter(needsReview);
    if (ui.view === "favorites") {
      const favs = favorites();
      return state.apps.filter((app) => favs[app.id]);
    }
    if (ui.view === "recent") {
      const byId = new Map(state.apps.map((app) => [app.id, app]));
      return recentEntries()
        .map((entry) => byId.get(entry.id))
        .filter(Boolean);
    }
    if (ui.view === "category") {
      return state.apps.filter((app) => app.category === ui.category &&
        (ui.genre === "all" || app._genres.includes(ui.genre)));
    }
    return state.apps.slice();
  }

  function sortApps(list, query) {
    const collator = new Intl.Collator(language, { sensitivity: "base", numeric: true });
    if (query) {
      const results = AppSearch.search(list, query, collator, isFavorite);
      approximateSearch = results.approximate;
      return results.apps;
    }
    approximateSearch = false;
    const ranks = recentRank();
    const categoryOrder = new Map(state.categories.map((c, index) => [c.id, index]));

    if (ui.view === "recent") return list;

    if (ui.sort === "recent") {
      return list.slice().sort((a, b) => {
        const ra = ranks.has(a.id) ? ranks.get(a.id) : 9999;
        const rb = ranks.has(b.id) ? ranks.get(b.id) : 9999;
        return ra - rb || collator.compare(a.name, b.name);
      });
    }

    if (ui.sort === "category") {
      return list.slice().sort((a, b) => {
        const ca = categoryOrder.has(a.category) ? categoryOrder.get(a.category) : 999;
        const cb = categoryOrder.has(b.category) ? categoryOrder.get(b.category) : 999;
        return ca - cb || collator.compare(a.name, b.name);
      });
    }

    return list.slice().sort((a, b) => collator.compare(a.name, b.name));
  }

  function visibleApps() {
    const query = ui.query.trim();
    const searchAll = query && ui.view !== "review" && !(inGamesView() && ui.genre !== "all");
    return sortApps(searchAll ? state.apps : baseApps(), query);
  }

  function renderList() {
    currentList = visibleApps();
    renderHeader();
    renderGrid();

    searchClear.hidden = !ui.query;
    searchInput.placeholder = t(ui.view === "review" ? "搜索待确认的应用" : searchInput.dataset.i18nPlaceholder);
    sortSelect.value = ui.sort;
    $("#footerCount").textContent = t("显示 {0} / {1} 个", currentList.length,
      ui.view === "review" ? state.apps.filter(needsReview).length : state.apps.length);
    $(".content-footer > span").textContent = t(ui.view === "review"
      ? "点击应用名称查看详情" : "双击卡片可快速启动 · 所有操作都在本机完成");
  }

  function renderHeader() {
    const query = ui.query.trim();
    let eyebrow = t("应用库");
    let title = t("全部软件");
    let subtitle = "";

    if (query) {
      eyebrow = t(ui.view === "review" ? "待确认" : "搜索");
      title = t(approximateSearch ? "近似匹配" : "搜索结果");
      subtitle = t("找到 {0} 个与「{1}」相关的应用", currentList.length, query);
    } else if (ui.view === "review") {
      eyebrow = t("分类");
      title = t("待确认");
      subtitle = t("选择合适的分类并确认。重新扫描时会保留你的选择。");
    } else if (ui.view === "favorites") {
      eyebrow = t("我的收藏");
      title = t("收藏的应用");
      subtitle = t("常用软件放在这里，启动更快");
    } else if (ui.view === "recent") {
      eyebrow = t("使用记录");
      title = t("最近使用");
      subtitle = t("最近从软件索引启动过的应用");
    } else if (ui.view === "category") {
      const meta = categoryMeta(ui.category);
      eyebrow = t("分类");
      title = meta.name;
      subtitle = meta.description + " · " + appCount(currentList.length);
    } else {
      subtitle = state.apps.length
        ? t("{0} 个应用，按用途整理 · 双击卡片或点击「打开」启动", state.apps.length)
        : t("等待扫描本机应用…");
    }

    $("#eyebrow").textContent = eyebrow;
    $("#pageTitle").textContent = title;
    $("#pageSubtitle").textContent = subtitle;
    $("#statApps").textContent = String(state.apps.length);
    $("#statCategories").textContent = String(
      state.categories.filter((c) => state.apps.some((app) => app.category === c.id)).length
    );
    $("#statFavorites").textContent = String(state.apps.filter(isFavorite).length);
    $("#versionLabel").textContent = "SoftwareIndex v" + state.appVersion;
    $("#scanTimeLabel").textContent = state.scanning
      ? t("正在扫描 {0}%", Math.round(progress.percent))
      : relativeTime(state.cachedAt);
  }

  function launchEntryLabel(app) {
    const target = app.launchTarget || "";
    if (app.launchKind === "appsfolder") {
      const site = /^([a-z0-9.-]+\.[a-z]{2,})-[a-f0-9]{8}_/i.exec(target);
      return site ? site[1] : target;
    }
    const parts = target.split(/[\\/]/);
    const pathLabel = parts.length <= 3 ? target : [parts[0], "…", ...parts.slice(-2)].join("\\");
    return [pathLabel, app.arguments].filter(Boolean).join(" ");
  }

  function categoryOptions(selected) {
    return state.categories.map(category =>
      '<option value="' + escapeHtml(category.id) + '"' + (category.id === selected ? " selected" : "") +
      ">" + escapeHtml(category.name) + "</option>"
    ).join("");
  }

  function reviewRow(app, iconHtml, entryInfo) {
    const label = entryInfo || app.publisher || appDescription(app);
    const selected = ui.reviewChoices.get(app.id) || app.category;
    return '<article class="review-row" data-id="' + escapeHtml(app.id) + '">' +
      '<button class="review-details" data-act="detail" title="' + escapeHtml(t("查看 {0} 的详情", app.name)) + '">' +
      iconHtml + '<span class="app-copy"><span class="app-name">' + escapeHtml(app.name) + '</span>' +
      '<span class="app-entry-label" title="' + escapeHtml(label) + '">' + escapeHtml(label) + '</span></span></button>' +
      '<p class="review-reason">' + escapeHtml(categoryReviewMessage(app)) + '</p>' +
      '<div class="review-actions"><select class="review-select" data-act="review-select" aria-label="' +
      escapeHtml(t("为 {0} 选择分类", app.name)) + '">' + categoryOptions(selected) + '</select>' +
      '<button type="button" class="confirm-category" data-act="confirm-category" aria-label="' +
      escapeHtml(t("确认 {0} 的分类", app.name)) + '">' + icon("check") + escapeHtml(t("确认")) + '</button></div></article>';
  }

  function renderGrid() {
    appGrid.classList.toggle("review-list", ui.view === "review");
    if (!currentList.length) {
      appGrid.innerHTML = "";
      appGrid.hidden = true;
      if (state.scanning && state.apps.length === 0) {
        emptyState.hidden = true;
        return;
      }
      emptyState.hidden = false;
      configureEmptyState();
      return;
    }

    emptyState.hidden = true;
    appGrid.hidden = false;
    const nameCounts = new Map();
    for (const app of state.apps) {
      const name = app.name.trim().normalize("NFKC").toLowerCase();
      nameCounts.set(name, (nameCounts.get(name) || 0) + 1);
    }
    appGrid.innerHTML = currentList.map((app, index) => {
      const meta = categoryMeta(app.category);
      const gameGenre = inGamesView() && app._genres.length
        ? genreName(ui.genre === "all" ? app._genres[0] : ui.genre) : "";
      const reviewMessage = categoryReviewMessage(app);
      const sharedName = nameCounts.get(app.name.trim().normalize("NFKC").toLowerCase()) > 1;
      const entryLabel = sharedName ? launchEntryLabel(app) : "";
      const entryInfo = [app.version ? t("版本 {0}", app.version) : "", entryLabel].filter(Boolean).join(" · ");
      const fav = isFavorite(app);
      const iconFile = app.iconFile
        ? "https://icons.softindex.local/" + encodeURIComponent(app.iconFile)
        : "";
      const canFolder = Boolean(app.folderPath || app.exePath || app.installPath);
      const letter = escapeHtml(firstChar(app.name));
      const img = iconFile
        ? '<img src="' + iconFile + '" alt="" loading="lazy" draggable="false">'
        : "";
      const letterStyle = iconFile ? "" : "display:grid";
      const iconHtml = '<span class="app-icon-wrap">' + img +
        '<span class="icon-letter" style="' + letterStyle + '">' + letter + "</span></span>";
      if (ui.view === "review") return reviewRow(app, iconHtml, entryInfo);
      return (
        '<article class="app-card" data-id="' + escapeHtml(app.id) + '" tabindex="0"' +
        ' style="--i:' + Math.min(index, 24) + ";--cat-color:" + meta.color + '"' +
        ' aria-label="' + escapeHtml([app.name, entryInfo, appDescription(app)].filter(Boolean).join(language === "en-US" ? ", " : "，")) + '">' +
        '<button class="fav-btn' + (fav ? " is-active" : "") + '" data-act="favorite" title="' +
        escapeHtml(t(fav ? "取消收藏" : "收藏")) + '" aria-label="' + escapeHtml(t(fav ? "取消收藏" : "收藏")) + '">' +
        icon("star") + "</button>" +
        '<div class="app-main" data-act="detail">' +
        iconHtml +
        '<div class="app-copy"><h3 class="app-name" title="' + escapeHtml(app.name) + '">' +
        escapeHtml(app.name) + '</h3>' +
        (entryInfo ? '<p class="app-entry-label" title="' +
          escapeHtml(entryLabel ? [entryInfo, app.launchTarget, app.arguments].filter(Boolean).join(" · ") : entryInfo) +
          '">' + escapeHtml(entryInfo) + '</p>' : '') +
        '<p class="app-desc" title="' + escapeHtml(appDescription(app)) + '">' +
        escapeHtml(appDescription(app)) + "</p></div>" +
        "</div>" +
        '<div class="app-bottom">' +
        '<div class="app-category-status">' +
        '<span class="app-cat"><i></i><span>' + escapeHtml(gameGenre || meta.name) + "</span></span>" +
        (reviewMessage
          ? '<button type="button" class="category-review" data-act="review-category" title="' +
            escapeHtml(reviewMessage) + '" aria-label="' + escapeHtml(t("分类置信度低，查看原因")) +
            '"><span aria-hidden="true">!</span></button>'
          : "") +
        "</div>" +
        '<div class="card-actions">' +
        '<button class="mini-btn" data-act="launch" title="' + escapeHtml(t("启动 {0}", app.name)) + '">' +
        icon("play") + escapeHtml(t("打开")) + "</button>" +
        (canFolder
          ? '<button class="mini-btn icon-only" data-act="folder" title="' + escapeHtml(t("打开所在目录")) + '" aria-label="' + escapeHtml(t("打开所在目录")) + '">' +
            icon("folder") + "</button>"
          : "") +
        "</div></div></article>"
      );
    }).join("");
  }

  function configureEmptyState() {
    const query = ui.query.trim();
    let title = t("没有找到应用");
    let text = t("换一个关键词试试，或者重新扫描本机软件。");
    let action = t("清空筛选");

    const reviewed = ui.view === "review" && !state.apps.some(needsReview) && !state.scanning && !state.error;
    $(".empty-graphic").innerHTML = icon(reviewed ? "check" : "box");
    if (reviewed) {
      title = t("没有待确认的分类");
      text = t("需要核对的应用会出现在这里。你随时可以在应用详情里修改分类。");
      action = t("查看全部应用");
      emptyActionMode = "all";
    } else if (query) {
      title = t("没有找到相关软件");
      text = t("没有找到与「{0}」匹配的软件。可以试试软件名、拼音首字母或功能关键词。", query);
      action = t("清空搜索");
      emptyActionMode = "clear";
    } else if (ui.view === "favorites") {
      title = t("还没有收藏");
      text = t("把常用软件收藏起来。点击卡片右上角的星标即可添加。");
      action = t("浏览全部应用");
      emptyActionMode = "all";
    } else if (ui.view === "recent") {
      title = t("还没有使用记录");
      text = t("从软件索引启动过的应用会自动出现在这里。");
      action = t("浏览全部应用");
      emptyActionMode = "all";
    } else if (inGamesView() && ui.genre !== "all") {
      title = t("这个游戏类型下没有应用");
      text = t("查看全部游戏，或选择另一个类型。");
      action = t("清除类型筛选");
      emptyActionMode = "genre";
    } else if (ui.view === "category") {
      title = t("这个分类还没有应用");
      text = t("自动分类可能把它放到了其他分类，可以搜索软件名称，或在详情里修改分类。");
      action = t("查看全部应用");
      emptyActionMode = "all";
    } else if (state.error) {
      title = t("扫描没有完成");
      text = state.error;
      action = t("重新扫描");
      emptyActionMode = "rescan";
    } else if (!state.scanning && hasState) {
      title = t("没有发现可启动的软件");
      text = t("可能是扫描范围里没有独立应用。点击重新扫描再试一次。");
      action = t("重新扫描");
      emptyActionMode = "rescan";
    }

    $("#emptyTitle").textContent = title;
    $("#emptyText").textContent = text;
    $("#emptyAction").textContent = action;
  }

  function renderDetail() {
    const app = state.apps.find((item) => item.id === ui.selectedId);
    if (!app) {
      closeDetail();
      return;
    }

    const meta = categoryMeta(app.category);
    const fav = isFavorite(app);
    const iconFile = app.iconFile
      ? "https://icons.softindex.local/" + encodeURIComponent(app.iconFile)
      : "";
    const img = iconFile
      ? '<img src="' + iconFile + '" alt="" draggable="false">'
      : "";
    const letterStyle = iconFile ? "" : "display:grid";
    const subline = [app.publisher, app.version ? "v" + app.version : ""]
      .filter(Boolean)
      .join(" · ") || (app.isStore ? t("Microsoft Store 应用") : t("本机应用"));

    const rows = [];
    if (app.publisher) rows.push([t("发布者"), app.publisher, false]);
    rows.push([t("版本"), app.version || t("未读取到版本号"), false]);
    if (app.folderPath) rows.push([t("安装目录"), app.folderPath, true]);
    if (app.exePath) rows.push([t("程序文件"), app.exePath, true]);
    if (app.launchKind === "appsfolder" && app.launchTarget) rows.push([t("应用标识"), app.launchTarget, true]);
    if (app.arguments) rows.push([t("启动参数"), app.arguments, false]);
    if (app.installedAt) rows.push([t("安装日期"), app.installedAt, false]);
    if (app.isStore) rows.push([t("来源"), t("Microsoft Store / 系统应用"), false]);
    if (app._genres.length) rows.push([t("游戏类型"), app._genres.map(genreName).join(" · "), false]);

    const canFolder = Boolean(app.folderPath || app.exePath || app.installPath);
    const categoryOverride = state.settings.categoryOverrides[app.id];
    const reviewMessage = categoryReviewMessage(app);
    const options = '<option value="auto"' + (categoryOverride ? '' : ' selected') + '>' +
      escapeHtml(t("自动判断")) + '</option>' + categoryOptions(categoryOverride);

    detailContent.dataset.id = app.id;
    detailContent.innerHTML =
      '<div class="detail-inner">' +
      '<div class="detail-top">' +
      '<span class="detail-top-label">' + escapeHtml(t("应用详情")) + '</span>' +
      '<div class="detail-top-actions">' +
      '<button class="detail-close' + (fav ? " is-fav" : "") + '" data-act="favorite" title="' +
      escapeHtml(t(fav ? "取消收藏" : "收藏")) + '">' + icon("star") + "</button>" +
      '<button class="detail-close" data-act="close" title="' + escapeHtml(t("关闭")) + '">' + icon("close") + "</button>" +
      "</div></div>" +
      '<div class="detail-hero" style="--cat-color:' + meta.color + '">' +
      '<div class="detail-icon">' + img +
      '<span class="icon-letter" style="' + letterStyle + '">' + escapeHtml(firstChar(app.name)) + "</span>" +
      "</div>" +
      '<div class="detail-heading">' +
      '<span class="detail-category"><i></i>' + escapeHtml(meta.name) + "</span>" +
      "<h2>" + escapeHtml(app.name) + "</h2>" +
      '<div class="detail-subline">' + escapeHtml(subline) + "</div>" +
      "</div></div>" +
      '<p class="detail-description">' + escapeHtml(appDescription(app)) + "</p>" +
      '<div class="detail-actions">' +
      '<button class="primary-btn" data-act="launch">' + icon("play") + escapeHtml(t("启动应用")) + "</button>" +
      (canFolder
        ? '<button class="ghost-btn" data-act="folder">' + icon("folder") + escapeHtml(t("打开目录")) + "</button>"
        : "") +
      "</div>" +
      '<div class="detail-section">' +
      '<div class="detail-section-title">' + escapeHtml(t("分类")) + '</div>' +
      '<div class="category-select-wrap">' +
      '<select class="category-select" id="detailCategory" aria-label="' + escapeHtml(t("分类")) + '"' +
      (reviewMessage ? ' aria-describedby="detailCategoryReview"' : "") + ">" + options + "</select>" +
      '<span data-icon="chevron"></span></div>' +
      (reviewMessage
        ? '<p class="category-review-message" id="detailCategoryReview"><strong>' +
          escapeHtml(t("分类置信度低")) + "</strong> " + escapeHtml(reviewMessage) + "</p>"
        : "") +
      "</div>" +
      '<div class="detail-section">' +
      '<div class="detail-section-title"><span>' + escapeHtml(t("应用信息")) + '</span>' +
      (app.folderPath || app.exePath
        ? '<button data-act="copy">' + escapeHtml(t("复制路径")) + '</button>'
        : "") +
      "</div>" +
      '<div class="info-list">' +
      rows.map(([label, value, copyable]) =>
        '<div class="info-row' + (copyable ? " path-row" : "") + '"' +
        (copyable ? ' data-copy="' + escapeHtml(value) + '" title="' + escapeHtml(t("点击复制")) + '"' : "") + ">" +
        '<span class="info-label">' + escapeHtml(label) + "</span>" +
        '<span class="info-value">' + escapeHtml(value) + "</span></div>"
      ).join("") +
      "</div></div>" +
      '<div class="detail-footer">' + icon("lock") + escapeHtml(t("信息来自本机扫描，不会上传")) + "</div>" +
      "</div>";

    mountIcons(detailContent);
  }

  function openDetail(id, focusCategory = false) {
    if (!state.apps.some(app => app.id === id)) return;
    ui.selectedId = id;
    clearTimeout(drawerCloseTimer);
    detailDrawer.hidden = false;
    drawerBackdrop.hidden = false;
    renderDetail();
    detailDrawer.scrollTop = 0;
    $(".app-body").inert = true;
    requestAnimationFrame(() => {
      if (ui.selectedId !== id) return;
      detailDrawer.classList.add("is-open");
      drawerBackdrop.classList.add("is-open");
      if (focusCategory) $("#detailCategory")?.focus();
      else detailContent.querySelector('[data-act="close"]')?.focus({ preventScroll: true });
    });
  }

  function closeDetail() {
    const id = ui.selectedId;
    ui.selectedId = null;
    $(".app-body").inert = false;
    if (id) {
      const row = appGrid.querySelector('[data-id="' + CSS.escape(id) + '"]');
      (row?.querySelector(".review-details") || row || searchInput).focus({ preventScroll: true });
    }
    detailDrawer.classList.remove("is-open");
    drawerBackdrop.classList.remove("is-open");
    clearTimeout(drawerCloseTimer);
    drawerCloseTimer = window.setTimeout(() => {
      if (!detailDrawer.classList.contains("is-open")) {
        detailDrawer.hidden = true;
        drawerBackdrop.hidden = true;
      }
    }, 250);
  }

  function updateScanUI() {
    const scanning = state.scanning;
    const apps = state.apps.length;
    const percent = Math.max(0, Math.min(100, Number(progress.percent) || 0));

    $("#rescanBtn").classList.toggle("is-scanning", scanning);
    $("#rescanBtn").disabled = scanning;
    const titlebarStatus = $("#titlebarStatus");
    titlebarStatus.textContent = scanning
      ? t("扫描中 {0}%", Math.round(percent))
      : state.error ? t("扫描有提示") : apps
        ? t("已索引 {0} 个应用", apps)
        : t("本机应用库");
    titlebarStatus.title = state.error || "";

    scanStrip.hidden = !(scanning && apps > 0);
    const scanMessage = progress.message?.[language === "en-US" ? "english" : "chinese"];
    $("#scanMessage").textContent = scanMessage || t("正在扫描…");
    $("#scanFill").style.width = percent + "%";
    $("#scanPercent").textContent = Math.round(percent) + "%";

    initialScan.hidden = !(scanning && apps === 0);
    $("#initialMessage").textContent = scanMessage || t("读取开始菜单和安装记录…");
    $("#initialFill").style.width = percent + "%";
    $("#initialPercent").textContent = Math.round(percent) + "%";

    $("#scanTimeLabel").textContent = scanning
      ? t("正在扫描 {0}%", Math.round(percent))
      : relativeTime(state.cachedAt);
  }

  function relativeTime(value) {
    if (!value) return t("等待扫描");
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return t("已更新");
    const diff = Math.max(0, (Date.now() - date.getTime()) / 1000);
    if (diff < 15) return t("刚刚更新");
    const relative = new Intl.RelativeTimeFormat(language);
    if (diff < 60) return t("{0} 更新", relative.format(-Math.floor(diff), "second"));
    if (diff < 3600) return t("{0} 更新", relative.format(-Math.floor(diff / 60), "minute"));
    if (diff < 86400) return t("{0} 更新", relative.format(-Math.floor(diff / 3600), "hour"));
    return t("{0} 更新", date.toLocaleDateString(language, { month: "short", day: "numeric" }));
  }

  function renderAboutData() {
    $("#aboutVersion").textContent = state.appVersion;
    $("#aboutCount").textContent = appCount(state.apps.length);
    $("#aboutPath").textContent = state.dataPath || "—";
    $("#aboutMode").textContent = state.portable ? t("便携版") : t("安装版");
  }

  function toast(message, type, undo) {
    if (!message) return;
    const stack = $("#toastStack");
    const node = document.createElement("div");
    node.className = "toast" + (type === "error" ? " is-error" : type === "success" ? " is-success" : "");
    node.innerHTML = icon(type === "error" ? "info" : type === "success" ? "check" : "check") +
      "<span>" + escapeHtml(message) + "</span>";
    stack.appendChild(node);
    const remove = () => {
      node.classList.add("is-leaving");
      window.setTimeout(() => node.remove(), 220);
    };
    if (undo) {
      const button = document.createElement("button");
      button.type = "button";
      button.textContent = t("撤销");
      button.addEventListener("click", () => { undo(); remove(); }, { once: true });
      node.appendChild(button);
    }
    window.setTimeout(remove, undo ? 6500 : 3400);
    while (stack.children.length > 4) stack.firstElementChild.remove();
  }

  function setView(view, category) {
    clearTimeout(detailClickTimer);
    ui.view = view;
    ui.category = category || "all";
    ui.genre = "all";
    ui.query = "";
    searchInput.value = "";
    renderAll();
    $("#content").scrollTo({ top: 0, behavior: "smooth" });
  }

  function toggleFavorite(id, next) {
    post({ action: "favorite", id, favorite: next });
  }

  function launchApp(id) {
    const card = appGrid.querySelector('[data-id="' + CSS.escape(id) + '"]');
    if (card) {
      card.classList.add("is-launching");
      window.setTimeout(() => card.classList.remove("is-launching"), 700);
    }
    post({ action: "launch", id });
  }

  function openFolder(id) {
    post({ action: "openFolder", id });
  }

  function post(message) {
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage(message);
    }
  }

  function handleHostMessage(event) {
    let msg = event.data;
    if (typeof msg === "string") {
      try { msg = JSON.parse(msg); } catch { return; }
    }
    if (!msg || !msg.type) return;

    switch (msg.type) {
      case "state":
        applyState(msg);
        break;

      case "scanStarted":
        state.scanning = true;
        state.error = null;
        lastErrorShown = "";
        progress = { percent: 0, message: null };
        updateScanUI();
        break;

      case "progress":
        state.scanning = true;
        progress = {
          percent: Number(msg.percent) || 0,
          message: msg.message || null,
        };
        updateScanUI();
        break;

      case "launchResult": {
        if (msg.ok) {
          toast(msg.warning || msg.message || t("正在启动…"), msg.warning ? "error" : "success");
          if (Array.isArray(msg.recent)) {
            state.settings.recent = msg.recent;
            renderSidebar();
            renderList();
          }
        } else {
          toast(msg.message || t("启动失败"), "error");
        }
        break;
      }

      case "folderResult":
        toast(msg.message || (msg.ok ? t("已打开目录") : t("无法打开目录")), msg.ok ? "success" : "error");
        break;

      case "favoriteChanged": {
        const app = state.apps.find((item) => item.id === msg.id);
        if (app) {
          state.settings.favorites[msg.id] = Boolean(msg.favorite);
          if (!msg.favorite) delete state.settings.favorites[msg.id];
          renderSidebar();
          renderList();
          if (ui.selectedId === msg.id) renderDetail();
          toast(msg.favorite ? t("已加入收藏") : t("已取消收藏"), "success");
        }
        break;
      }

      case "appUpdated": {
        if (msg.app) {
          const id = msg.app.id;
          const position = currentList.findIndex(item => item.id === id);
          const reviewing = ui.view === "review" && msg.categoryOverride && position >= 0;
          const restoreFocus = reviewing && appGrid.contains(document.activeElement);
          ui.reviewChoices.delete(id);
          const index = state.apps.findIndex((item) => item.id === msg.app.id);
          if (index >= 0) state.apps[index] = normalizeApp(msg.app);
          if (msg.categoryOverride) {
            state.settings.categoryOverrides[msg.app.id] = msg.categoryOverride;
          } else {
            delete state.settings.categoryOverrides[msg.app.id];
          }
          renderAll();
          if (restoreFocus) {
            const next = appGrid.children[Math.min(position, currentList.length - 1)];
            (next?.querySelector(".review-select") || $("#emptyAction")).focus();
          }
          if (reviewing) {
            toast(t("已将 {0} 归入「{1}」", msg.app.name, categoryName(msg.categoryOverride)), "success", () => {
              if (state.settings.categoryOverrides[id] === msg.categoryOverride) {
                post({ action: "setCategory", id, category: "auto" });
              }
            });
          } else {
            toast(t("分类已更新"), "success");
          }
        }
        break;
      }

      case "toast":
        toast(msg.message || "", msg.error ? "error" : "info");
        break;

      case "windowState":
        maximized = Boolean(msg.maximized);
        renderMaximizeButton();
        break;
    }
  }

  function bind() {
    document.addEventListener("error", (event) => {
      const image = event.target;
      const fallback = image instanceof HTMLImageElement ? image.nextElementSibling : null;
      if (fallback?.classList.contains("icon-letter")) {
        image.style.display = "none";
        fallback.style.display = "grid";
      }
    }, true);
    mountIcons(document);

    document.querySelectorAll("[data-win]").forEach((button) => {
      button.addEventListener("click", () => {
        post({ action: "window", cmd: button.dataset.win });
      });
    });

    $("#titlebarDrag").addEventListener("mousedown", (event) => {
      if (event.button !== 0) return;
      if (event.target.closest("button")) return;
      event.preventDefault();
      post({ action: "window", cmd: "drag" });
    });

    document.querySelectorAll("[data-view]").forEach((button) => {
      button.addEventListener("click", () => setView(button.dataset.view));
    });

    categoryNav.addEventListener("click", (event) => {
      const button = event.target.closest("[data-category]");
      if (!button) return;
      setView("category", button.dataset.category);
    });

    gameGenreSelect.addEventListener("change", () => {
      ui.genre = gameGenreSelect.value;
      renderList();
    });

    searchInput.addEventListener("input", () => {
      ui.query = searchInput.value;
      renderList();
      $("#content").scrollTop = 0;
    });

    searchInput.addEventListener("keydown", (event) => {
      if (event.isComposing || event.keyCode === 229) return;
      if (event.key === "Enter") {
        if (currentList.length) openDetail(currentList[0].id);
      } else if (event.key === "Escape") {
        if (ui.query) {
          ui.query = "";
          searchInput.value = "";
          renderList();
        } else {
          searchInput.blur();
        }
      }
    });

    searchClear.addEventListener("click", () => {
      ui.query = "";
      searchInput.value = "";
      searchInput.focus();
      renderList();
    });

    languageSelect.addEventListener("change", () => {
      post({ action: "setLanguage", language: languageSelect.value });
    });

    sortSelect.addEventListener("change", () => {
      ui.sort = sortSelect.value;
      localStorage.setItem("softindex.sort", ui.sort);
      renderList();
    });

    $("#rescanBtn").addEventListener("click", () => {
      if (!state.scanning) post({ action: "rescan" });
    });

    appGrid.addEventListener("change", (event) => {
      if (!event.target.matches(".review-select")) return;
      ui.reviewChoices.set(event.target.closest(".review-row").dataset.id, event.target.value);
    });

    appGrid.addEventListener("click", (event) => {
      const card = event.target.closest(".app-card, .review-row");
      if (!card) return;
      const id = card.dataset.id;
      const actionNode = event.target.closest("[data-act]");
      const action = actionNode ? actionNode.dataset.act : "detail";
      if (card.classList.contains("review-row")) {
        if (action === "confirm-category") {
          if (event.detail > 1) return;
          post({ action: "setCategory", id, category: card.querySelector(".review-select").value });
        } else if (action === "detail") {
          openDetail(id, true);
        }
        return;
      }
      if (action === "launch") {
        launchApp(id);
      } else if (action === "folder") {
        openFolder(id);
      } else if (action === "favorite") {
        const app = state.apps.find((item) => item.id === id);
        if (app) toggleFavorite(id, !isFavorite(app));
      } else if (action === "review-category") {
        clearTimeout(detailClickTimer);
        openDetail(id, true);
      } else {
        clearTimeout(detailClickTimer);
        detailClickTimer = window.setTimeout(() => openDetail(id), 220);
      }
    });

    appGrid.addEventListener("dblclick", (event) => {
      const actionNode = event.target.closest("[data-act]");
      if (actionNode && actionNode.dataset.act !== "detail") return;
      const card = event.target.closest(".app-card");
      if (!card) return;
      clearTimeout(detailClickTimer);
      closeDetail();
      launchApp(card.dataset.id);
    });

    appGrid.addEventListener("keydown", (event) => {
      const card = event.target.closest(".app-card");
      if (!card || event.target.closest("button, select")) return;
      if (event.key === "Enter" || event.key === " ") {
        event.preventDefault();
        openDetail(card.dataset.id);
      } else if (event.key.toLowerCase() === "l" && event.ctrlKey) {
        event.preventDefault();
        launchApp(card.dataset.id);
      }
    });

    $("#emptyAction").addEventListener("click", () => {
      if (emptyActionMode === "rescan") {
        post({ action: "rescan" });
      } else if (emptyActionMode === "all") {
        setView("all");
      } else if (emptyActionMode === "genre") {
        ui.genre = "all";
        gameGenreSelect.value = "all";
        renderList();
      } else if (ui.query) {
        ui.query = "";
        searchInput.value = "";
        renderList();
      } else {
        setView("all");
      }
    });

    drawerBackdrop.addEventListener("click", closeDetail);
    detailDrawer.addEventListener("click", (event) => {
      const actionNode = event.target.closest("[data-act]");
      if (!actionNode) {
        const copyRow = event.target.closest("[data-copy]");
        if (copyRow) post({ action: "copyText", text: copyRow.dataset.copy });
        return;
      }

      const id = ui.selectedId;
      const action = actionNode.dataset.act;
      const app = state.apps.find((item) => item.id === id);
      if (action === "close") {
        closeDetail();
      } else if (action === "launch") {
        launchApp(id);
      } else if (action === "folder") {
        openFolder(id);
      } else if (action === "favorite" && app) {
        toggleFavorite(id, !isFavorite(app));
      } else if (action === "copy") {
        const text = app ? (app.exePath || app.folderPath) : "";
        if (text) post({ action: "copyText", text });
      }
    });

    detailDrawer.addEventListener("change", (event) => {
      if (!event.target.classList.contains("category-select")) return;
      const id = ui.selectedId;
      if (!id) return;
      post({ action: "setCategory", id, category: event.target.value });
    });

    $("#aboutBtn").addEventListener("click", openAbout);
    $("#aboutClose").addEventListener("click", closeAbout);
    $("#aboutDone").addEventListener("click", closeAbout);
    $("#openDataBtn").addEventListener("click", () => post({ action: "openDataFolder" }));
    aboutBackdrop.addEventListener("click", (event) => {
      if (event.target === aboutBackdrop) closeAbout();
    });

    document.addEventListener("keydown", (event) => {
      if (event.isComposing || event.keyCode === 229) return;
      if (event.key === "Escape" && !aboutBackdrop.hidden) {
        closeAbout();
        return;
      }
      if (event.key === "Escape" && ui.selectedId) {
        closeDetail();
        return;
      }
      if (ui.selectedId || !aboutBackdrop.hidden || event.target.closest("select")) return;
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k") {
        event.preventDefault();
        searchInput.focus();
        searchInput.select();
        return;
      }
      if (event.key === "/" && document.activeElement !== searchInput) {
        event.preventDefault();
        searchInput.focus();
        return;
      }
      if (event.key === "Escape" && ui.query) {
        ui.query = "";
        searchInput.value = "";
        renderList();
      }
    });
  }

  function openAbout() {
    renderAboutData();
    aboutBackdrop.hidden = false;
    requestAnimationFrame(() => aboutBackdrop.classList.add("is-open"));
  }

  function closeAbout() {
    aboutBackdrop.classList.remove("is-open");
    window.setTimeout(() => {
      if (!aboutBackdrop.classList.contains("is-open")) aboutBackdrop.hidden = true;
    }, 180);
  }

  if (window.chrome && window.chrome.webview) {
    window.chrome.webview.addEventListener("message", handleHostMessage);
  }

  bind();
  renderLanguage();
  post({ action: "ready" });
})();
