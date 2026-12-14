/* ============================================================
   Woodbury Co-op status site — vanilla JS, no build, no CDN
   ============================================================ */

(function () {
  "use strict";

  // ---------- 0. Theme toggle ---------------------------------
  const root = document.documentElement;
  const themeBtn = document.getElementById("theme-toggle");
  function readPreference(key) {
    try { return localStorage.getItem(key); } catch (_) { return null; }
  }
  function savePreference(key, value) {
    try { localStorage.setItem(key, value); } catch (_) { /* Preferences are optional. */ }
  }
  const savedTheme = readPreference("wbc-theme");
  if (savedTheme === "light" || savedTheme === "dark") {
    root.setAttribute("data-theme", savedTheme);
  }
  themeBtn?.addEventListener("click", () => {
    const next = root.getAttribute("data-theme") === "light" ? "dark" : "light";
    root.setAttribute("data-theme", next);
    savePreference("wbc-theme", next);
  });

  const byId = (id) => document.getElementById(id);
  const reduce = matchMedia("(prefers-reduced-motion: reduce)");
  const fxBtn = byId("fx-toggle");
  const effects = (on) => {
    document.body.classList.toggle("fx-off", !on);
    fxBtn.setAttribute("aria-pressed", String(on));
  };
  effects(readPreference("wbc-fx") === "on" || (!reduce.matches && readPreference("wbc-fx") !== "off"));
  fxBtn.addEventListener("click", () => {
    const on = fxBtn.getAttribute("aria-pressed") !== "true";
    effects(on);
    savePreference("wbc-fx", on ? "on" : "off");
  });

  let elapsed = 0;
  setInterval(() => {
    if (!document.hidden && !document.body.classList.contains("fx-off")) {
      byId("rec-time").textContent = new Date(++elapsed * 1000).toISOString().slice(11, 19);
    }
  }, 1000);

  const menu = byId("nav-toggle");
  const nav = byId("primary");
  function expandNav(show) {
    menu.setAttribute("aria-expanded", String(show));
    nav.classList.toggle("expanded", show);
  }
  menu.addEventListener("click", () => expandNav(!nav.classList.contains("expanded")));
  document.addEventListener("click", (e) => {
    if (!menu.contains(e.target)) expandNav(false);
  });
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && nav.classList.contains("expanded")) {
      expandNav(false);
      menu.focus();
    }
  });
  document.querySelectorAll("#connection button").forEach((button) => {
    button.addEventListener("click", () => {
      for (const other of document.querySelectorAll("#connection button")) {
        other.setAttribute("aria-pressed", String(other === button));
        byId(other.dataset.mode).hidden = other !== button;
      }
    });
  });
  function revealDetails() {
    const target = byId(location.hash.slice(1));
    if (target?.tagName === "DETAILS") target.open = true;
  }
  window.addEventListener("hashchange", revealDetails);
  revealDetails();
  initGallery();
  initScrollSpy();

  function initGallery() {
    const strip = byId("shots");
    const shots = [...strip.querySelectorAll(".shot")];
    const dialog = byId("viewer");
    let current = 0;
    const step = () => shots[1].offsetLeft - shots[0].offsetLeft;
    const update = () => {
      const first = Math.round(strip.scrollLeft / step());
      const last = Math.min(shots.length, first + Math.round(strip.clientWidth / step()));
      byId("slide-count").textContent = (first === last - 1 ? last : (first + 1) + "–" + last) + " / " + shots.length;
      byId("prev-shot").disabled = strip.scrollLeft < 2;
      byId("next-shot").disabled = strip.scrollLeft + strip.clientWidth >= strip.scrollWidth - 2;
    };
    strip.addEventListener("scroll", update, { passive: true });
    window.addEventListener("resize", update);
    update();
    const shift = (dir) => strip.scrollBy({ left: dir * step(), behavior: reduce.matches ? "instant" : "smooth" });
    byId("prev-shot").onclick = () => shift(-1);
    byId("next-shot").onclick = () => shift(1);
    function show(i) {
      current = (i + shots.length) % shots.length;
      const shot = shots[current];
      const img = shot.querySelector("img");
      byId("view-photo").src = img.src;
      byId("view-photo").alt = img.alt;
      byId("view-label").textContent = (current + 1) + " / " + shots.length + "   " + img.alt;
      byId("view-text").textContent = shot.querySelector("figcaption").lastChild.textContent;
      if (!dialog.open) dialog.showModal();
    }
    shots.forEach((shot, i) => {
      shot.querySelector("a").addEventListener("click", (e) => {
        if (!dialog.showModal || e.ctrlKey || e.metaKey || e.shiftKey) return;
        e.preventDefault();
        show(i);
      });
    });
    byId("close-viewer").onclick = () => dialog.close();
    byId("view-next").onclick = () => show(current + 1);
    byId("view-back").onclick = () => show(current - 1);
    dialog.addEventListener("keydown", (e) => {
      if (e.key === "ArrowLeft") show(current - 1);
      if (e.key === "ArrowRight") show(current + 1);
    });
    dialog.addEventListener("click", (e) => { if (e.target === dialog) dialog.close(); });
  }

  // Load each section independently so a missing history file leaves setup usable.
  async function load(path, id, render) {
    try {
      const res = await fetch(path, { cache: "no-cache" });
      if (!res.ok) throw new Error(String(res.status));
      render(await res.json());
    } catch (error) {
      console.error("Could not load " + path, error);
      const warning = document.createElement("p");
      warning.className = "load-warning";
      warning.textContent = "Couldn’t load this section. Refresh the page to try again.";
      byId(id).appendChild(warning);
    }
  }

  load("data/sync-status.json", "scene-grid", ({ meta, scenes }) => {
    renderScenes(scenes);
    renderGitHubPanel(meta);
    if (meta.subhead) byId("hero-subhead").textContent = meta.subhead;
  });
  load("data/systems.json", "systems-grid", ({ systems }) => { renderSystems(systems); initFilters(); });
  load("data/changelog.json", "timeline", renderTimeline);
  load("data/roadmap.json", "milestone-row", (data) => {
    renderRoadmap(data);
    renderCommits(data);
  });
  load("downloads/build-info.json", "hero-meta", (build) => {
    const version = build.plugin;
    const bundle = "downloads/woodbury-coop-latest.7z?v=" + encodeURIComponent(version);
    byId("hero-repo").href = byId("download-build").href = bundle;
    byId("notes").href = "downloads/woodbury-" + encodeURIComponent(version) + "-discord.txt";
    const size = (build.sizeBytes / 1048576).toFixed(1);
    byId("hero-repo").querySelector("span").textContent = "Download v" + version;
    byId("hero-meta").textContent = "Test build  ·  " + size + " MB  ·  Protocol " + build.protocol + "  ·  " + build.builtAtUtc.slice(0, 10);
    byId("download-note").textContent = "v" + version + " · " + size + " MB · Protocol " + build.protocol + ". Both players need this version.";
    byId("build-proof").textContent = build.validation;
    byId("report").href = "https://github.com/tudorek12345/fears-to-fathom-woodbury-getaway-mp-mod/blob/main/docs/VALIDATION-" + encodeURIComponent(version) + ".md";
    byId("download-hash").textContent = build.archiveSha256;
    const copy = byId("copy-hash");
    copy.hidden = !navigator.clipboard;
    copy.onclick = async () => {
      try {
        await navigator.clipboard.writeText(build.archiveSha256);
        copy.textContent = "Copied";
      } catch {
        copy.textContent = "Select the hash to copy";
      }
    };
  });

  // ---------- 3. Scene cards ----------------------------------
  function renderScenes(scenes) {
    const grid = document.getElementById("scene-grid");
    if (!grid || !scenes) return;
    grid.innerHTML = "";

    for (const s of scenes) {
      const card = document.createElement("details");
      card.className = "scene-card";
      card.dataset.scene = s.id;

      const head = `
        <summary>
          <div class="scene-card-head">
            <h3>${escapeHtml(s.name)}</h3>
          </div>
          <div class="scene-card-status">${escapeHtml(s.status)}</div>
          <p class="scene-card-summary">${escapeHtml(s.summary)}</p>
          <div class="expand-hint"><span>Show details</span></div>
        </summary>
        <div class="scene-card-detail">
          <div>
            <h4>Implemented (${s.synced.length})</h4>
            <ul>${s.synced.map((x) => `<li>${escapeHtml(x)}</li>`).join("")}</ul>
          </div>
          <div class="not-synced">
            <h4>Not yet (${s.notSynced.length})</h4>
            <ul>${s.notSynced.map((x) => `<li>${escapeHtml(x)}</li>`).join("")}</ul>
          </div>
        </div>
        ${
          s.syncedFiles && s.syncedFiles.length
            ? `<div class="scene-card-files">Files: ${s.syncedFiles
                .map(
                  (f) =>
                    `<a href="https://github.com/tudorek12345/fears-to-fathom-woodbury-getaway-mp-mod/blob/main/${escapeHtml(
                      f
                    )}" target="_blank" rel="noopener noreferrer"><code>${escapeHtml(
                      f.split("/").pop()
                    )}</code></a>`
                )
                .join(" · ")}</div>`
            : ""
        }
      `;
      card.innerHTML = head;
      card.addEventListener("toggle", () => { card.querySelector(".expand-hint span").textContent = card.open ? "Hide details" : "Show details"; });
      grid.appendChild(card);
    }
  }

  // ---------- 4. System matrix --------------------------------
  function renderSystems(rows) {
    const grid = document.getElementById("systems-grid");
    if (!grid || !rows) return;
    grid.innerHTML = "";
    for (const r of rows) {
      const row = document.createElement("div");
      row.className = "system-row";
      row.dataset.status = r.status;
      row.innerHTML = `
        <div>
          <div class="system-row-name">${escapeHtml(r.name)}</div>
          <div class="system-row-note">${escapeHtml(r.note)}</div>
        </div>
        <span class="pill pill-${r.status}">${r.status === "done" ? "implemented" : escapeHtml(r.status)}</span>
      `;
      grid.appendChild(row);
    }
  }

  function initFilters() {
    const chips = [...document.querySelectorAll("#filter-chips .chip")];
    const rows = [...document.querySelectorAll("#systems-grid .system-row")];
    const input = byId("system-search");
    let filter = "all";
    function update() {
      const query = input.value.toLowerCase().trim();
      let count = 0;
      for (const row of rows) {
        const show = (filter === "all" || row.dataset.status === filter) && row.textContent.toLowerCase().includes(query);
        row.classList.toggle("is-hidden", !show);
        if (show) count++;
      }
      byId("feature-count").textContent = count ? count + " of " + rows.length : "No results";
    }
    for (const chip of chips) {
      chip.hidden = chip.dataset.filter !== "all" && !rows.some((row) => row.dataset.status === chip.dataset.filter);
      chip.onclick = () => {
        for (const other of chips) {
          other.classList.toggle("is-active", other === chip);
          other.setAttribute("aria-pressed", String(other === chip));
        }
        filter = chip.dataset.filter;
        update();
      };
    }
    input.oninput = update;
    update();
  }

  // ---------- 5. Timeline -------------------------------------
  function renderTimeline(changelog) {
    const tl = document.getElementById("timeline");
    if (!tl || !changelog) return;
    tl.innerHTML = "";

    // Unreleased (grouped)
    const unr = document.createElement("details");
    unr.className = "tl-entry";
    unr.open = true;
    const groupsHtml = changelog.unreleased.groups
      .map(
        (g) => `
        <h4 style="margin:14px 0 6px;font-size:13px;text-transform:uppercase;letter-spacing:1.5px;color:var(--accent-2);">${escapeHtml(
          g.section
        )}</h4>
        <ul>${g.bullets.map((b) => `<li>${escapeHtml(b)}</li>`).join("")}</ul>
      `
      )
      .join("");
    unr.innerHTML = `
      <summary>
        <div class="tl-head">
          <h3>${escapeHtml(changelog.unreleased.label || "Latest")}</h3>
          <span class="tl-meta">${escapeHtml(changelog.unreleased.rangeNote || "")}</span>
        </div>
      </summary>
      <div class="tl-body">${groupsHtml}</div>
    `;
    tl.appendChild(unr);

    // History (collapsed)
    for (const v of changelog.history) {
      const ent = document.createElement("details");
      ent.className = "tl-entry";
      ent.innerHTML = `
        <summary>
          <div class="tl-head">
            <h3>v${escapeHtml(v.version)}</h3>
            <span class="tl-meta">${v.bullets.length} change${v.bullets.length === 1 ? "" : "s"}</span>
          </div>
        </summary>
        <div class="tl-body">
          <ul>${v.bullets.map((b) => `<li>${escapeHtml(b)}</li>`).join("")}</ul>
        </div>
      `;
      tl.appendChild(ent);
    }
  }

  // ---------- 5b. Roadmap -------------------------------------
  function renderRoadmap(roadmap) {
    if (!roadmap) return;

    // Headline features (top of roadmap section)
    const fs = document.getElementById("feature-strip");
    if (fs && roadmap.headlineFeatures) {
      fs.innerHTML = roadmap.headlineFeatures
        .map(
          (f) => `
        <article class="feature-card">
          <span class="feature-status">${escapeHtml(f.status)}</span>
          <h4>${escapeHtml(f.title)}</h4>
          <p>${escapeHtml(f.summary)}</p>
          <div class="feature-meta">
            ${f.scenes && f.scenes.length ? `<span>${escapeHtml(f.scenes.join(" · "))}</span>` : ""}
          </div>
        </article>`
        )
        .join("");
    }

    const usList = document.getElementById("unsynced-list");
    if (usList && roadmap.unsyncedScenes) {
      usList.innerHTML = roadmap.unsyncedScenes
        .map(
          (s) => `
        <article class="unsynced-card">
          <header class="unsynced-head">
            <h4>${escapeHtml(s.name)}</h4>
          </header>
          <p class="bug-detail">${escapeHtml(s.impact)}</p>
        </article>`
        )
        .join("");
    }

    // Milestones
    const ms = document.getElementById("milestone-row");
    if (ms && roadmap.milestones) {
      ms.innerHTML = roadmap.milestones
        .map(
          (m) => `
        <div class="milestone-card">
          <div class="milestone-id">v${escapeHtml(m.id)}</div>
          <h4>${escapeHtml(m.title)}</h4>
          <p class="milestone-sub">${escapeHtml(m.subtitle)}</p>
          <ul>${m.items.map((i) => `<li>${escapeHtml(i)}</li>`).join("")}</ul>
        </div>`
        )
        .join("");
    }

  }

  // ---------- 5c. GitHub panel --------------------------------
  function renderGitHubPanel(meta) {
    if (!meta || !meta.repo) return;
    const base = meta.repo.replace(/\/$/, "");
    const set = (id, href) => {
      const el = document.getElementById(id);
      if (el) el.href = href;
    };
    set("get-card-gh",       base);
    set("gh-link-code",      base);
    set("gh-link-commits",   base + "/commits/main");
    set("gh-link-issues",    base + "/issues");
    set("gh-link-pulls",     base + "/pulls");
    set("gh-link-releases",  base + "/releases");
    set("gh-link-readme",    base + "#readme");
    set("gh-link-changelog", base + "/blob/main/CHANGELOG.md");
    set("gh-link-actions",   base + "/actions");
    set("gh-more",           base + "/commits/main");

  }

  function renderCommits(roadmap) {
    const base = "https://github.com/tudorek12345/fears-to-fathom-woodbury-getaway-mp-mod";
    const list = document.getElementById("commit-list");
    if (list && roadmap && roadmap.recentCommits) {
      list.innerHTML = roadmap.recentCommits
        .map(
          (c) => `
        <li class="commit-row">
          <a class="commit-sha" href="${escapeHtml(base)}/commit/${escapeHtml(
            c.sha
          )}" target="_blank" rel="noopener noreferrer">${escapeHtml(c.sha)}</a>
          <span class="commit-subject">${escapeHtml(c.subject)}</span>
        </li>`
        )
        .join("");
    }
  }

  function initScrollSpy() {
    const links = document.querySelectorAll(".topnav a");
    const map = new Map();
    links.forEach((a) => {
      const id = a.getAttribute("href").slice(1);
      const sec = document.getElementById(id);
      if (sec) map.set(sec, a);
    });
    if (!map.size || !window.IntersectionObserver) return;

    const io = new IntersectionObserver(
      (entries) => {
        // pick the entry whose top is closest to the top of the viewport while still intersecting
        let candidate = null;
        for (const e of entries) {
          if (e.isIntersecting) {
            if (!candidate || e.boundingClientRect.top < candidate.boundingClientRect.top) {
              candidate = e;
            }
          }
        }
        if (!candidate) return;
        links.forEach((a) => a.classList.remove("is-active"));
        const link = map.get(candidate.target);
        link && link.classList.add("is-active");
      },
      { rootMargin: "-30% 0px -60% 0px", threshold: [0, 0.25, 0.5, 1] }
    );

    for (const sec of map.keys()) io.observe(sec);
  }

  function escapeHtml(str) {
    if (str == null) return "";
    return String(str)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }
})();
