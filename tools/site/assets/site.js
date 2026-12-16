// Triforge's website: search, the reference's filters, copy buttons. Every page reads and navigates without it.
(function () {
  "use strict";
  var root = document.documentElement.getAttribute("data-root") || "";
  var $ = function (sel, el) { return (el || document).querySelector(sel); };
  var $$ = function (sel, el) { return Array.prototype.slice.call((el || document).querySelectorAll(sel)); };

  // --- the menu on a small screen: Escape closes it, a link too
  var toggle = $("#navtoggle");
  if (toggle) {
    document.addEventListener("keydown", function (e) {
      if (e.key === "Escape" && toggle.checked) { toggle.checked = false; toggle.focus(); }
    });
    var here = $(".side a[aria-current]");
    var side = $(".side");
    var place = function () {
      if (here && side && side.offsetParent) side.scrollTop = Math.max(0, here.offsetTop - side.clientHeight / 2);
    };
    place();
    toggle.addEventListener("change", place);
  }

  // --- the reference's menu: a filter over every type
  var filter = $("#typefilter");
  if (filter) {
    filter.closest("[hidden]").hidden = false;
    var groups = $$(".side details.typegroup");
    var none = $("#typefilter-none");
    var wasOpen = groups.map(function (g) { return g.open; });
    filter.addEventListener("input", function () {
      var q = filter.value.trim().toLowerCase(), shown = 0;
      groups.forEach(function (g, i) {
        var any = 0;
        $$("li", g).forEach(function (li) {
          var ok = !q || li.getAttribute("data-n").indexOf(q) >= 0;
          li.hidden = !ok;
          if (ok) any++;
        });
        g.hidden = !any;
        g.open = q ? true : wasOpen[i];
        shown += any;
      });
      none.hidden = shown !== 0;
    });
  }

  // --- a type's page: a filter over its members
  var mf = $("#memberfilter");
  if (mf) {
    mf.closest("[hidden]").hidden = false;
    var rows = $$("table.members tbody tr"), details = $$(".member"), count = $("#memberfilter-count");
    mf.addEventListener("input", function () {
      var q = mf.value.trim().toLowerCase(), n = 0;
      rows.forEach(function (r) {
        var ok = !q || r.textContent.toLowerCase().indexOf(q) >= 0;
        r.hidden = !ok;
        if (ok) n++;
      });
      details.forEach(function (d) {
        d.hidden = !!q && d.textContent.toLowerCase().indexOf(q) < 0;
      });
      count.textContent = q ? n + " of " + rows.length + " members" : "";
    });
  }

  // --- a table wider than its column can be scrolled from the keyboard
  $$(".tablewrap").forEach(function (w) {
    if (w.scrollWidth > w.clientWidth + 1) { w.tabIndex = 0; w.setAttribute("role", "region"); w.setAttribute("aria-label", "Table, scrolls sideways"); }
  });

  // --- on paper, every folded list is open
  window.addEventListener("beforeprint", function () { $$("main details").forEach(function (d) { d.open = true; }); });

  // --- code blocks: a Copy button
  if (navigator.clipboard) {
    $$(".code").forEach(function (box) {
      var b = document.createElement("button");
      b.type = "button";
      b.className = "copy";
      b.textContent = "Copy";
      b.addEventListener("click", function () {
        navigator.clipboard.writeText($("pre", box).textContent).then(function () {
          b.textContent = "Copied";
          setTimeout(function () { b.textContent = "Copy"; }, 1600);
        });
      });
      box.classList.add("has-copy");
      box.insertBefore(b, box.firstChild);
    });
    // a heading's # : its address goes to the clipboard as well
    $$("a.anchor").forEach(function (a) {
      a.addEventListener("click", function () {
        navigator.clipboard.writeText(a.href).catch(function () {});
      });
    });
  }

  // --- "On this page": the heading being read
  var tocLinks = $$(".toc--side a");
  if (tocLinks.length && "IntersectionObserver" in window) {
    var byId = {};
    tocLinks.forEach(function (a) { byId[decodeURIComponent(a.hash.slice(1))] = a; });
    var current = null;
    var io = new IntersectionObserver(function (entries) {
      entries.forEach(function (en) {
        if (en.isIntersecting && byId[en.target.id]) {
          if (current) current.classList.remove("is-here");
          current = byId[en.target.id];
          current.classList.add("is-here");
        }
      });
    }, { rootMargin: "-70px 0px -70% 0px" });
    Object.keys(byId).forEach(function (id) { var el = document.getElementById(id); if (el) io.observe(el); });
  }

  // --- the words searched for, marked on the page reached (?hl=words)
  var hl = new URLSearchParams(location.search).get("hl");
  if (hl) {
    var words = hl.toLowerCase().split(/\s+/).filter(function (w) { return w.length > 1; });
    var main = $("#main"), first = null;
    if (main && words.length) {
      var walker = document.createTreeWalker(main, NodeFilter.SHOW_TEXT, {
        acceptNode: function (n) {
          var p = n.parentNode;
          return p.closest("script,style,.toc,.crumbs,.pager,mark") ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_ACCEPT;
        }
      });
      var nodes = [], node;
      while ((node = walker.nextNode())) nodes.push(node);
      nodes.forEach(function (n) {
        var text = n.nodeValue, low = text.toLowerCase(), at = 0, frag = null;
        for (;;) {
          var best = -1, len = 0;
          words.forEach(function (w) {
            var i = low.indexOf(w, at);
            if (i >= 0 && (best < 0 || i < best)) { best = i; len = w.length; }
          });
          if (best < 0) break;
          frag = frag || document.createDocumentFragment();
          frag.appendChild(document.createTextNode(text.slice(at, best)));
          var m = document.createElement("mark");
          m.textContent = text.slice(best, best + len);
          frag.appendChild(m);
          first = first || m;
          at = best + len;
        }
        if (frag) {
          frag.appendChild(document.createTextNode(text.slice(at)));
          n.parentNode.replaceChild(frag, n);
        }
      });
      if (first) {
        var target = location.hash && document.getElementById(decodeURIComponent(location.hash.slice(1)));
        var inTarget = target && $("mark", target.closest(".member, tr, section") || target);
        if (!target) first.scrollIntoView({ block: "center" });
        else if (!inTarget) target.scrollIntoView();
      }
    }
  }

  // --- search
  var dialog = $("#search"), openBtn = $("#searchbtn");
  if (!dialog || !openBtn || !dialog.showModal) return;
  openBtn.hidden = false;
  var input = $("input", dialog), list = $(".search__list", dialog), status = $(".search__status", dialog);
  var data = null, loading = false, selected = -1, shown = [];
  var KIND = { c: "class", n: "enum", s: "struct", i: "interface", r: "record", d: "delegate", m: "method", p: "property", f: "field", e: "event", v: "value" };

  function load(done) {
    if (data) return done();
    if (loading) return;
    loading = true;
    status.textContent = "Loading the index…";
    var t0 = performance.now(), left = 2;
    ["search-symbols.js", "search-text.js"].forEach(function (file) {
      var s = document.createElement("script");
      s.src = root + "assets/" + file;
      s.onload = function () {
        if (--left) return;
        var sym = window.TF_SYMBOLS, txt = window.TF_TEXT;
        data = { pages: sym.pages, sym: sym.items, txt: txt, symLow: [], ownLow: [], txtLow: [] };
        for (var i = 0; i < sym.items.length; i++) {
          data.symLow.push(sym.items[i][0].toLowerCase());
          data.ownLow.push((sym.items[i][4] || "").toLowerCase());
        }
        for (var j = 0; j < txt.length; j++) data.txtLow.push([txt[j][0].toLowerCase(), txt[j][1].toLowerCase(), txt[j][4].toLowerCase()]);
        window.TF_SEARCH_LOAD_MS = performance.now() - t0;
        done();
      };
      s.onerror = function () { status.textContent = "The search index could not be read."; };
      document.head.appendChild(s);
    });
  }

  function humps(name) {   // PlayEffectFile -> pef
    return name.replace(/[^A-Z0-9]/g, "").toLowerCase();
  }

  function search(q) {
    var t0 = performance.now();
    var ql = q.toLowerCase().trim(), out = [];
    if (!ql) return out;
    var words = ql.split(/\s+/);
    var dotted = ql.indexOf(".") > 0 && words.length === 1;
    var tail = dotted ? ql.slice(ql.lastIndexOf(".") + 1) : ql;
    var head = dotted ? ql.slice(0, ql.lastIndexOf(".")) : "";
    var i, s, score;
    for (i = 0; i < data.sym.length; i++) {
      var name = data.symLow[i], it = data.sym[i], owner = data.ownLow[i], isType = !it[4];
      score = 0;
      if (dotted) {
        var full = owner ? owner + "." + name : name;
        if (full === ql) score = 1100;
        else if (name === tail && owner && (owner === head || owner.slice(-head.length - 1) === "." + head || head.slice(-owner.length - 1) === "." + owner)) score = 1050;
        else if (name === tail && head.indexOf(owner.replace(/^game/, "")) >= 0 && owner) score = 900;
        else if (full.indexOf(ql) === 0) score = 800 - (full.length - ql.length);
        else if (owner && owner.indexOf(head) >= 0 && name.indexOf(tail) === 0) score = 600 - (name.length - tail.length);
        else if (full.indexOf(ql) > 0) score = 450;
      } else if (words.length === 1) {
        if (name === ql) score = isType ? 1000 : 960;
        else if (name.indexOf(ql) === 0) score = (isType ? 760 : 720) - Math.min(100, name.length - ql.length);
        else if (ql.length > 1 && ql.length <= 6 && humps(it[0]).indexOf(ql) === 0 && it[0].toLowerCase() !== it[0]) score = isType ? 560 : 520;
        else if (name.indexOf(ql) > 0) score = (isType ? 500 : 460) - Math.min(100, name.length - ql.length);
        else if (ql.length > 3 && it[5] && it[5].toLowerCase().indexOf(ql) >= 0) score = isType ? 180 : 120;
      } else {
        var hay = name + " " + owner + " " + (it[5] || "").toLowerCase(), all = true, inName = 0;
        for (s = 0; s < words.length; s++) {
          if (hay.indexOf(words[s]) < 0) { all = false; break; }
          if (name.indexOf(words[s]) >= 0 || owner.indexOf(words[s]) >= 0) inName++;
        }
        if (all) score = 150 + inName * 150;
      }
      if (score > 0) out.push([score, 0, i]);
    }
    for (i = 0; i < data.txt.length; i++) {
      var low = data.txtLow[i];
      score = 0;
      var headTxt = low[1] || low[0];
      if (headTxt === ql) score = low[1] ? 940 : 980;
      else if (headTxt.indexOf(ql) === 0) score = 700;
      else if (headTxt.indexOf(ql) > 0) score = 620;
      else if (low[2].indexOf(ql) >= 0) score = 300;
      else if (words.length > 1) {
        var both = low[0] + " " + low[1] + " " + low[2], ok = true, inHead = 0;
        for (s = 0; s < words.length; s++) {
          if (both.indexOf(words[s]) < 0) { ok = false; break; }
          if (headTxt.indexOf(words[s]) >= 0 || low[0].indexOf(words[s]) >= 0) inHead++;
        }
        if (ok) score = 200 + inHead * 120;
      }
      if (score > 0) out.push([score, 1, i]);
    }
    out.sort(function (a, b) { return b[0] - a[0] || a[1] - b[1] || a[2] - b[2]; });
    window.TF_SEARCH_LAST_MS = performance.now() - t0;
    window.TF_SEARCH_LAST_COUNT = out.length;
    return out;
  }

  function el(tag, cls, text) {
    var e = document.createElement(tag);
    if (cls) e.className = cls;
    if (text != null) e.textContent = text;
    return e;
  }

  function snippet(text, q) {
    var i = text.toLowerCase().indexOf(q.toLowerCase().split(/\s+/)[0]);
    var from = Math.max(0, i - 60);
    return (from > 0 ? "… " : "") + text.slice(from, from + 200);
  }

  function withMarks(node, text, q) {
    var low = text.toLowerCase(), words = q.toLowerCase().split(/[\s.]+/).filter(Boolean), at = 0;
    for (;;) {
      var best = -1, len = 0;
      for (var k = 0; k < words.length; k++) {
        var i = low.indexOf(words[k], at);
        if (i >= 0 && (best < 0 || i < best)) { best = i; len = words[k].length; }
      }
      if (best < 0) break;
      node.appendChild(document.createTextNode(text.slice(at, best)));
      node.appendChild(el("mark", "", text.slice(best, best + len)));
      at = best + len;
    }
    node.appendChild(document.createTextNode(text.slice(at)));
  }

  function show() {
    var q = input.value.trim();
    list.textContent = "";
    shown = [];
    selected = -1;
    if (!q) { status.textContent = "Type a name or a few words: types, members, events, guides."; return; }
    var found = search(q), max = Math.min(found.length, 60);
    status.textContent = found.length ? found.length + (found.length === 1 ? " result" : " results") + (found.length > max ? ", the first " + max + " shown" : "") : "Nothing found for “" + q + "”.";
    var hlq = encodeURIComponent(q.replace(/\./g, " "));
    for (var k = 0; k < max; k++) {
      var f = found[k], a = el("a"), li = el("li");
      a.setAttribute("role", "option");
      a.id = "sr" + k;
      if (f[1] === 0) {
        var it = data.sym[f[2]], kind = KIND[it[1]];
        a.href = root + data.pages[it[2]] + "?hl=" + hlq + (it[3] ? "#" + encodeURIComponent(it[3]) : "");
        a.appendChild(el("span", "b b--" + kind, kind));
        var nm = el("span", "search__name is-code");
        if (it[4]) nm.appendChild(el("span", "search__where", it[4] + "."));
        withMarks(nm, it[0], q);
        a.appendChild(nm);
        if (it[5]) a.appendChild(el("span", "search__text", it[5]));
      } else {
        var tx = data.txt[f[2]];
        a.href = root + tx[2].replace("#", "?hl=" + hlq + "#");
        if (tx[2].indexOf("#") < 0) a.href = root + tx[2] + "?hl=" + hlq;
        a.appendChild(el("span", "b b--guide", tx[3]));
        var nm2 = el("span", "search__name");
        withMarks(nm2, tx[1] || tx[0], q);
        if (tx[1]) nm2.appendChild(el("span", "search__where", " — " + tx[0]));
        a.appendChild(nm2);
        var sn = el("span", "search__text");
        withMarks(sn, snippet(tx[4], q), q);
        a.appendChild(sn);
      }
      li.appendChild(a);
      list.appendChild(li);
      shown.push(a);
    }
    select(shown.length ? 0 : -1);
  }

  function select(i) {
    if (selected >= 0 && shown[selected]) shown[selected].setAttribute("aria-selected", "false");
    selected = i;
    if (i >= 0 && shown[i]) {
      shown[i].setAttribute("aria-selected", "true");
      shown[i].scrollIntoView({ block: "nearest" });
      input.setAttribute("aria-activedescendant", shown[i].id);
    } else input.removeAttribute("aria-activedescendant");
  }

  function open() {
    if (dialog.open) return;
    dialog.showModal();
    input.focus();
    input.select();
    load(show);
  }

  openBtn.addEventListener("click", open);
  document.addEventListener("keydown", function (e) {
    var typing = /^(INPUT|TEXTAREA|SELECT)$/.test(e.target.tagName) || e.target.isContentEditable;
    if ((e.key === "k" || e.key === "K") && (e.ctrlKey || e.metaKey)) { e.preventDefault(); open(); }
    else if (e.key === "/" && !typing && !e.ctrlKey && !e.metaKey && !e.altKey) { e.preventDefault(); open(); }
  });
  input.addEventListener("input", function () { if (data) show(); });
  input.addEventListener("keydown", function (e) {
    if (e.key === "ArrowDown") { e.preventDefault(); if (shown.length) select((selected + 1) % shown.length); }
    else if (e.key === "ArrowUp") { e.preventDefault(); if (shown.length) select((selected - 1 + shown.length) % shown.length); }
    else if (e.key === "Enter") { e.preventDefault(); if (shown[selected]) location.href = shown[selected].href; }
  });
  $(".search__close", dialog).addEventListener("click", function () { dialog.close(); });
  dialog.addEventListener("click", function (e) { if (e.target === dialog) dialog.close(); });
  dialog.addEventListener("close", function () { openBtn.focus(); });
  window.TF_SEARCH = { open: open, run: function (q) { input.value = q; show(); } };
})();
