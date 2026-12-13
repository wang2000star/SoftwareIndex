"use strict";

const AppSearch = (() => {
  function normalize(value) {
    return String(value ?? "").normalize("NFKC").toLowerCase()
      .replace(/([a-z0-9])\+\+/g, "$1plusplus").replace(/([a-z0-9])#/g, "$1sharp")
      .replace(/[^\p{L}\p{N}]+/gu, "");
  }

  function index(app, genreTerms = []) {
    const aliases = [...(app.aliases || []), ...(app.searchPurposeTerms || [])];
    const terms = [app.name, app.productName, app.pinyin, ...aliases, ...genreTerms];
    const fields = [...terms, app.initials, app.version, app.publisher, app.description,
      app.englishDescription, app.fileDescription, app.installPath, app.categoryName];
    // Keep spaces between independent fields. A match may span words inside a field.
    const keys = new Set([...fields.map(normalize), ...(app.searchKey || "").split(" ")]);
    const fuzzy = new Set();
    for (const term of terms) {
      if (!term) continue;
      fuzzy.add(normalize(term));
      for (const word of term.split(/[^\p{L}\p{N}]+/u)) fuzzy.add(normalize(word));
    }
    return {
      name: normalize(app.name), initials: normalize(app.initials), pinyin: normalize(app.pinyin),
      aliases: new Set(aliases.map(normalize)), text: [...keys].join(" "),
      fuzzy: [...fuzzy].filter(word => word.length >= 2 && word.length <= 100).map(word => Array.from(word)),
    };
  }

  function score(entry, query, tokens) {
    if (entry.name === query) return 1000;
    if (entry.pinyin === query) return 850;
    if (entry.initials === query) return 760;
    if (entry.name.startsWith(query)) return 700;
    if (entry.aliases.has(query)) return 650;
    if (entry.name.includes(query)) return 540;
    if (entry.pinyin.startsWith(query)) return 460;
    if (entry.text.includes(query)) return 220;
    if (tokens.length > 1 && tokens.every(token => entry.text.includes(token))) return 160;
    return -1;
  }

  function editDistance(query, term) {
    let previous = Array.from({ length: term.length + 1 }, (_, index) => index);
    let twoRowsBack = [];
    for (let row = 1; row <= query.length; row++) {
      const current = [row];
      for (let column = 1; column <= term.length; column++) {
        current[column] = Math.min(
          current[column - 1] + 1,
          previous[column] + 1,
          previous[column - 1] + (query[row - 1] === term[column - 1] ? 0 : 1)
        );
        if (row > 1 && column > 1 && query[row - 1] === term[column - 2] && query[row - 2] === term[column - 1]) {
          current[column] = Math.min(current[column], twoRowsBack[column - 2] + 1);
        }
      }
      twoRowsBack = previous;
      previous = current;
    }
    return previous[term.length];
  }

  function typoDistance(entry, token) {
    const letters = Array.from(token);
    const shortHan = /^\p{Script=Han}{2}$/u.test(token);
    if ((!shortHan && letters.length < 3) || letters.length > 48) return Infinity;
    const limit = letters.length >= 7 ? 2 : 1;
    let nearest = Infinity;
    for (const term of entry.fuzzy) {
      const difference = Math.abs(letters.length - term.length);
      if (difference > limit || (letters.length <= 3 && difference)) continue;
      const distance = editDistance(letters, term);
      if (distance <= limit) nearest = Math.min(nearest, distance);
      if (nearest <= 1) break;
    }
    return nearest;
  }

  function approximateDistance(entry, query, tokens) {
    let best = typoDistance(entry, query);
    // A mixed query such as “必剪 剪缉” must still match every word.
    if (tokens.length > 1 && tokens.length <= 8 && tokens.some(token => entry.text.includes(token))) {
      let total = 0;
      for (const token of tokens) {
        if (!entry.text.includes(token)) total += typoDistance(entry, token);
        if (total > 2) break;
      }
      if (total <= 2) best = Math.min(best, total);
    }
    return best;
  }

  function search(apps, input, collator, isFavorite) {
    const query = normalize(input);
    const tokens = input.split(/\s+/u).map(normalize).filter(Boolean);
    if (!query) return { apps: [], approximate: false };
    let matches = apps.map(app => ({ app, rank: score(app._search, query, tokens) }))
      .filter(item => item.rank >= 0);
    const fallback = matches.length === 0 && query.length <= 96;
    if (fallback) {
      matches = apps.map(app => ({ app, rank: -approximateDistance(app._search, query, tokens) }))
        .filter(item => Number.isFinite(item.rank));
    }
    matches.sort((a, b) => b.rank - a.rank ||
      Number(isFavorite(b.app)) - Number(isFavorite(a.app)) ||
      collator.compare(a.app.name, b.app.name));
    return { apps: matches.map(item => item.app), approximate: fallback && matches.length > 0 };
  }

  return { index, search };
})();

if (typeof module !== "undefined") module.exports = AppSearch;
