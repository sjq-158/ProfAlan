window.profAlan = {
    /** Light or dark, as chosen with the switch, or as the system prefers when nothing was chosen. */
    currentTheme() {
        const chosen = document.documentElement.dataset.theme;
        if (chosen === "dark" || chosen === "light") return chosen;
        return matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
    },
    setTheme(theme) {
        document.documentElement.dataset.theme = theme;
        try { localStorage.setItem("profalan.theme", theme); } catch { }
    },
    storage: {
        area: function (session) { return session ? window.sessionStorage : window.localStorage; },
        get: function (key, session) {
            try { return this.area(session).getItem(key); } catch (e) { return null; }
        },
        set: function (key, value, session) {
            try { this.area(session).setItem(key, value); } catch (e) { }
        },
        remove: function (key, session) {
            try { this.area(session).removeItem(key); } catch (e) { }
        }
    },

    // Converts a pointer position into the SVG's own coordinate system so dragging works at any zoom.
    svgPoint: function (svg, clientX, clientY) {
        if (!svg || !svg.getScreenCTM) return { x: 0, y: 0 };
        var pt = svg.createSVGPoint();
        pt.x = clientX;
        pt.y = clientY;
        var p = pt.matrixTransform(svg.getScreenCTM().inverse());
        return { x: p.x, y: p.y };
    },

    // Wheel zoom needs a non-passive listener so the page does not scroll underneath the canvas.
    attachWheelZoom: function (element, dotnet) {
        if (!element || element.__profAlanWheel) return;
        var handler = function (e) {
            e.preventDefault();
            dotnet.invokeMethodAsync("OnWheelZoom", e.deltaY, e.clientX, e.clientY);
        };
        element.addEventListener("wheel", handler, { passive: false });
        element.__profAlanWheel = handler;
    },

    // On the canvas, editing shortcuts belong to the diagram, not to the page (select all, bookmark, scroll).
    guardCanvasKeys: function (element) {
        if (!element || element.__profAlanKeys) return;
        var handler = function (e) {
            if (e.target !== element) return;
            var mod = e.ctrlKey || e.metaKey;
            if ((mod && /^[acdvxyz]$/i.test(e.key)) || (!mod && /^Arrow|^Backspace$/.test(e.key))) e.preventDefault();
        };
        element.addEventListener("keydown", handler);
        element.__profAlanKeys = handler;
    },

    detachWheelZoom: function (element) {
        if (element && element.__profAlanWheel) {
            element.removeEventListener("wheel", element.__profAlanWheel);
            delete element.__profAlanWheel;
        }
    },

    toggleFullscreen: function (element) {
        if (!element) return;
        if (document.fullscreenElement) document.exitFullscreen();
        else if (element.requestFullscreen) element.requestFullscreen().catch(function () { });
    },

    watchFullscreen: function (element, dotnet) {
        if (!element || element.__profAlanFullscreen) return;
        var handler = function () {
            dotnet.invokeMethodAsync("OnFullscreenChanged", document.fullscreenElement === element);
        };
        document.addEventListener("fullscreenchange", handler);
        element.__profAlanFullscreen = handler;
    },

    unwatchFullscreen: function (element) {
        if (element && element.__profAlanFullscreen) {
            document.removeEventListener("fullscreenchange", element.__profAlanFullscreen);
            delete element.__profAlanFullscreen;
        }
    },

    svgScale: function (svg) {
        var ctm = svg && svg.getScreenCTM ? svg.getScreenCTM() : null;
        return ctm ? ctm.a : 1;
    },

    // Guided tour: where the highlighted element is, after scrolling it into view.
    tourRect: function (selector, scroll) {
        var element = selector ? document.querySelector(selector) : null;
        if (!element) return null;
        if (scroll) element.scrollIntoView({ block: "center", inline: "nearest", behavior: "instant" });
        var r = element.getBoundingClientRect();
        return { x: r.left, y: r.top, width: r.width, height: r.height, viewWidth: window.innerWidth, viewHeight: window.innerHeight };
    },

    tourWatch: function (dotnet) {
        var pending = false;
        var handler = function () {
            if (pending) return;
            pending = true;
            requestAnimationFrame(function () { pending = false; dotnet.invokeMethodAsync("Reposition"); });
        };
        var keys = function (e) {
            if (e.target && /input|textarea|select/i.test(e.target.tagName)) return;
            if (e.key === "ArrowRight" || e.key === "ArrowLeft" || e.key === "Escape") dotnet.invokeMethodAsync("OnTourKey", e.key);
        };
        window.addEventListener("resize", handler);
        window.addEventListener("scroll", handler, true);
        window.addEventListener("keydown", keys);
        return { dispose: function () {
            window.removeEventListener("resize", handler);
            window.removeEventListener("scroll", handler, true);
            window.removeEventListener("keydown", keys);
        } };
    },

    scrollIntoView: function (element) {
        if (element) element.scrollIntoView({ block: "nearest", behavior: "smooth" });
    },

    scrollToOffset: function (element, top) {
        if (element) element.scrollTo({ top: Math.max(0, top), behavior: "smooth" });
    },

    scrollChatLogs: function () {
        document.querySelectorAll("[data-chat-log]").forEach(function (log) { log.scrollTo({ top: log.scrollHeight, behavior: "smooth" }); });
    },

    focus: function (element) {
        if (element) element.focus();
    },

    copyText: function (text) {
        return navigator.clipboard ? navigator.clipboard.writeText(text).then(function () { return true; }, function () { return false; }) : false;
    },

    downloadText: function (filename, text) {
        var blob = new Blob([text], { type: "application/json" });
        var url = URL.createObjectURL(blob);
        var a = document.createElement("a");
        a.href = url;
        a.download = filename;
        a.click();
        URL.revokeObjectURL(url);
    },

    motion: {
        reduced: function () {
            return window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        },

        // Reveals the children of every [data-reveal] container with a stagger once it scrolls into view.
        watchReveals: function () {
            if (profAlan.motion.reduced() || !("IntersectionObserver" in window)) return;
            document.documentElement.classList.add("motion-ok");

            var io = new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) {
                    if (!entry.isIntersecting) return;
                    entry.target.setAttribute("data-revealed", "");
                    io.unobserve(entry.target);
                });
            }, { threshold: 0.12, rootMargin: "0px 0px -40px 0px" });

            var bind = function () {
                document.querySelectorAll("[data-reveal]:not([data-reveal-bound])").forEach(function (el) {
                    el.setAttribute("data-reveal-bound", "");
                    Array.prototype.forEach.call(el.children, function (child, i) { child.style.setProperty("--i", i); });
                    io.observe(el);
                });
            };
            bind();
            new MutationObserver(bind).observe(document.body, { childList: true, subtree: true });
        },

        // Runs input strings through the landing page's machine: the diagram draws itself, then a token
        // travels each transition while the input is read, and the run ends in an accept or reject verdict.
        // The step player: the token runs along the arrow just taken, the way the tutorial machine plays.
        travelToken: function (svg, key) {
            if (!svg) return;
            var path = svg.querySelector('[data-edge="' + CSS.escape(key) + '"]');
            var token = svg.querySelector("[data-token]");
            if (!path || !token) return;
            if (token._frame) cancelAnimationFrame(token._frame);
            svg.querySelectorAll("[data-edge].is-hot").forEach(function (p) { p.classList.remove("is-hot"); });
            var length = path.getTotalLength();
            var started = performance.now();
            var ease = function (t) { return t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2; };
            path.classList.add("is-hot");
            token.style.opacity = "1";
            var tick = function (now) {
                var t = Math.min((now - started) / 600, 1);
                var p = path.getPointAtLength(ease(t) * length);
                token.setAttribute("cx", p.x);
                token.setAttribute("cy", p.y);
                if (t < 1) { token._frame = requestAnimationFrame(tick); return; }
                token.style.opacity = "0";
                path.classList.remove("is-hot");
            };
            token._frame = requestAnimationFrame(tick);
        },

        liveMachine: function (root) {
            var svg = root.querySelector("svg");
            var delta = JSON.parse(root.getAttribute("data-delta"));
            var words = JSON.parse(root.getAttribute("data-words"));
            var finals = root.getAttribute("data-final").split(",");
            var token = svg.querySelector("[data-token]");
            var chips = root.querySelector("[data-chips]");
            var verdict = root.querySelector("[data-verdict]");
            var alive = true;
            var visible = true;
            var ease = function (t) { return t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2; };
            var state = function (name) { return svg.querySelector('[data-state="' + name + '"]'); };
            var edge = function (id) { return svg.querySelector('[data-edge="' + id + '"]'); };

            var io = new IntersectionObserver(function (entries) { visible = entries[0].isIntersecting; });
            io.observe(root);

            // A clock that only advances while the machine is on screen and the tab is visible.
            var run = function (ms, onFrame) {
                return new Promise(function (resolve) {
                    var elapsed = 0;
                    var last = performance.now();
                    var tick = function (now) {
                        if (!alive) return resolve();
                        if (visible && !document.hidden) elapsed += now - last;
                        last = now;
                        var t = Math.min(elapsed / ms, 1);
                        if (onFrame) onFrame(t);
                        if (t >= 1) resolve(); else requestAnimationFrame(tick);
                    };
                    requestAnimationFrame(tick);
                });
            };

            var travel = function (path) {
                var length = path.getTotalLength();
                token.style.opacity = "1";
                return run(760, function (t) {
                    var p = path.getPointAtLength(ease(t) * length);
                    token.setAttribute("cx", p.x);
                    token.setAttribute("cy", p.y);
                }).then(function () { token.style.opacity = "0"; });
            };

            var reset = function () {
                svg.querySelectorAll("[data-state]").forEach(function (s) { s.classList.remove("is-active", "is-accept", "is-reject"); });
                verdict.className = "lm-verdict";
                verdict.textContent = "";
            };

            var intro = function () {
                svg.querySelectorAll("[data-edge]").forEach(function (path, i) {
                    var length = path.getTotalLength();
                    path.style.strokeDasharray = length;
                    path.animate([{ strokeDashoffset: length }, { strokeDashoffset: 0 }],
                        { duration: 800, delay: 250 + i * 110, easing: "cubic-bezier(.2,.7,.2,1)", fill: "both" })
                        .finished.then(function () { path.style.strokeDasharray = ""; });
                });
                svg.querySelectorAll("[data-state], [data-start]").forEach(function (g, i) {
                    g.animate([{ opacity: 0, transform: "scale(.3)" }, { opacity: 1, transform: "scale(1)" }],
                        { duration: 650, delay: i * 140, easing: "cubic-bezier(.34,1.56,.64,1)", fill: "backwards" });
                });
                svg.querySelectorAll("[data-label]").forEach(function (el, i) {
                    el.animate([{ opacity: 0 }, { opacity: 1 }], { duration: 400, delay: 900 + i * 60, fill: "backwards" });
                });
                return run(1700);
            };

            var play = async function (word) {
                reset();
                chips.innerHTML = word.split("").map(function (c) { return '<span class="lm-chip">' + c + "</span>"; }).join("");
                var cells = chips.children;
                Array.prototype.forEach.call(cells, function (cell, i) {
                    cell.animate([{ opacity: 0, transform: "translateY(8px)" }, { opacity: 1, transform: "none" }],
                        { duration: 350, delay: i * 70, easing: "cubic-bezier(.2,.7,.2,1)", fill: "backwards" });
                });
                var current = "q0";
                state(current).classList.add("is-active");
                await run(700);

                for (var i = 0; i < word.length && alive; i++) {
                    cells[i].classList.add("is-next");
                    await run(300);
                    var move = delta[current][word[i]];
                    var path = edge(move[0]);
                    path.classList.add("is-hot");
                    state(current).classList.remove("is-active");
                    await travel(path);
                    path.classList.remove("is-hot");
                    cells[i].classList.remove("is-next");
                    cells[i].classList.add("is-read");
                    current = move[1];
                    state(current).classList.add("is-active");
                    state(current).animate([{ transform: "scale(1.18)" }, { transform: "scale(1)" }],
                        { duration: 420, easing: "cubic-bezier(.34,1.56,.64,1)" });
                }
                if (!alive) return;

                var accepted = finals.indexOf(current) >= 0;
                state(current).classList.add(accepted ? "is-accept" : "is-reject");
                verdict.textContent = accepted ? "Accepted" : "Rejected";
                verdict.className = "lm-verdict " + (accepted ? "is-accept" : "is-reject");
                verdict.animate([{ opacity: 0, transform: "scale(.6)" }, { opacity: 1, transform: "scale(1.08)", offset: 0.6 }, { transform: "scale(1)" }],
                    { duration: 500, easing: "cubic-bezier(.2,.7,.2,1)" });
                if (!accepted) {
                    state(current).animate([{ translate: "0" }, { translate: "-5px" }, { translate: "5px" }, { translate: "-3px" }, { translate: "0" }],
                        { duration: 420, delay: 150 });
                }
                await run(2200);
                await chips.animate([{ opacity: 1 }, { opacity: 0 }], { duration: 300, fill: "forwards" }).finished;
                chips.getAnimations().forEach(function (a) { a.cancel(); });
            };

            var loop = async function () {
                await intro();
                for (var n = 0; alive; n++) await play(words[n % words.length]);
            };

            if (!profAlan.motion.reduced()) loop();
            else state("q0").classList.add("is-active");

            return { dispose: function () { alive = false; io.disconnect(); } };
        }
    }
};

document.addEventListener("DOMContentLoaded", function () { profAlan.motion.watchReveals(); });
