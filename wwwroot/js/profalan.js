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
        },

        // A clock that only advances while the element is on screen and the tab is visible.
        clock: function (root) {
            var c = { alive: true, visible: true };
            var io = new IntersectionObserver(function (entries) { c.visible = entries[0].isIntersecting; });
            io.observe(root);
            c.run = function (ms, onFrame) {
                return new Promise(function (resolve) {
                    var elapsed = 0;
                    var last = performance.now();
                    var tick = function (now) {
                        if (!c.alive) return resolve();
                        if (c.visible && !document.hidden) elapsed += now - last;
                        last = now;
                        var t = Math.min(elapsed / ms, 1);
                        if (onFrame) onFrame(t);
                        if (t >= 1) resolve(); else requestAnimationFrame(tick);
                    };
                    requestAnimationFrame(tick);
                });
            };
            c.dispose = function () { c.alive = false; io.disconnect(); };
            return c;
        },

        // The landing page's NFA, PDA, Turing machine and grammar demos, each looping on its own inputs.
        showcase: function (root) {
            var motion = profAlan.motion;
            var clocks = [];
            var ease = function (t) { return t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2; };
            var pop = [{ opacity: 0, transform: "scale(.6)" }, { opacity: 1, transform: "scale(1.08)", offset: 0.6 }, { transform: "scale(1)" }];

            var chipsFor = function (box, word) {
                box.innerHTML = word.split("").map(function (c) { return '<span class="lm-chip">' + c + "</span>"; }).join("");
                Array.prototype.forEach.call(box.children, function (cell, i) {
                    cell.animate([{ opacity: 0, transform: "translateY(8px)" }, { opacity: 1, transform: "none" }],
                        { duration: 350, delay: i * 70, easing: "cubic-bezier(.2,.7,.2,1)", fill: "backwards" });
                });
                return box.children;
            };
            var verdictOf = function (card) {
                var el = card.querySelector("[data-verdict]");
                return {
                    clear: function () { el.className = "lm-verdict"; el.textContent = ""; },
                    show: function (ok, text) {
                        el.textContent = text || (ok ? "Accepted" : "Rejected");
                        el.className = "lm-verdict " + (ok ? "is-accept" : "is-reject");
                        el.animate(pop, { duration: 500, easing: "cubic-bezier(.2,.7,.2,1)" });
                    }
                };
            };
            var travel = function (clock, token, path, ms) {
                var length = path.getTotalLength();
                token.style.opacity = "1";
                path.classList.add("is-hot");
                return clock.run(ms, function (t) {
                    var p = path.getPointAtLength(ease(t) * length);
                    token.setAttribute("cx", p.x);
                    token.setAttribute("cy", p.y);
                }).then(function () { token.style.opacity = "0"; path.classList.remove("is-hot"); });
            };
            var bump = function (el) { el.animate([{ transform: "scale(1.18)" }, { transform: "scale(1)" }], { duration: 420, easing: "cubic-bezier(.34,1.56,.64,1)" }); };
            var fadeOut = function (el) { return el.animate([{ opacity: 1 }, { opacity: 0 }], { duration: 300, fill: "forwards" }).finished.then(function () { el.getAnimations().forEach(function (a) { a.cancel(); }); }); };

            var nfa = async function (card, clock) {
                var svg = card.querySelector("svg");
                var chips = card.querySelector("[data-chips]");
                var setText = card.querySelector("[data-set]");
                var verdict = verdictOf(card);
                var delta = { q0: { a: [["q0-q0", "q0"], ["q0-q1", "q1"]], b: [["q0-q0", "q0"]] }, q1: { b: [["q1-q2", "q2"]] }, q2: {} };
                var state = function (n) { return svg.querySelector('[data-state="' + n + '"]'); };
                var mark = function (set) {
                    svg.querySelectorAll("[data-state]").forEach(function (s) { s.classList.toggle("is-active", set.indexOf(s.dataset.state) >= 0); });
                    setText.textContent = set.length ? "{" + set.join(", ") + "}" : "∅";
                };
                for (var n = 0; clock.alive; n++) {
                    var word = ["bab", "aba", "aab"][n % 3];
                    svg.querySelectorAll("[data-state]").forEach(function (s) { s.classList.remove("is-accept", "is-reject"); });
                    verdict.clear();
                    var cells = chipsFor(chips, word);
                    var current = ["q0"];
                    mark(current);
                    await clock.run(800);
                    for (var i = 0; i < word.length && clock.alive; i++) {
                        cells[i].classList.add("is-next");
                        await clock.run(300);
                        var moves = [];
                        current.forEach(function (s) {
                            var options = delta[s][word[i]] || [];
                            if (!options.length) state(s).animate([{ opacity: 1 }, { opacity: 0.25 }, { opacity: 1 }], { duration: 700 });
                            options.forEach(function (m) { moves.push(m); });
                        });
                        svg.querySelectorAll("[data-state]").forEach(function (s) { s.classList.remove("is-active"); });
                        await Promise.all(moves.map(function (m) {
                            var token = document.createElementNS("http://www.w3.org/2000/svg", "circle");
                            token.setAttribute("r", "5");
                            token.setAttribute("class", "lm-token");
                            svg.appendChild(token);
                            return travel(clock, token, svg.querySelector('[data-edge="' + m[0] + '"]'), 760).then(function () { token.remove(); });
                        }));
                        current = moves.map(function (m) { return m[1]; }).filter(function (s, k, all) { return all.indexOf(s) === k; }).sort();
                        mark(current);
                        current.forEach(function (s) { bump(state(s)); });
                        cells[i].classList.remove("is-next");
                        cells[i].classList.add("is-read");
                    }
                    if (!clock.alive) return;
                    var ok = current.indexOf("q2") >= 0;
                    if (ok) state("q2").classList.add("is-accept");
                    verdict.show(ok);
                    await clock.run(2200);
                    await fadeOut(chips);
                }
            };

            var pda = async function (card, clock) {
                var svg = card.querySelector("svg");
                var chips = card.querySelector("[data-chips]");
                var stack = card.querySelector("[data-stack]");
                var token = svg.querySelector("[data-token]");
                var verdict = verdictOf(card);
                var state = function (n) { return svg.querySelector('[data-state="' + n + '"]'); };
                var edge = function (id) { return svg.querySelector('[data-edge="' + id + '"]'); };
                var go = async function (from, to, id) {
                    state(from).classList.remove("is-active");
                    await travel(clock, token, edge(id), 700);
                    state(to).classList.add("is-active");
                    bump(state(to));
                };
                for (var n = 0; clock.alive; n++) {
                    var word = ["aabb", "aab", "aaabbb"][n % 3];
                    svg.querySelectorAll("[data-state]").forEach(function (s) { s.classList.remove("is-active", "is-accept", "is-reject"); });
                    verdict.clear();
                    stack.innerHTML = "";
                    var cells = chipsFor(chips, word);
                    var current = "p";
                    var ok = true;
                    state("p").classList.add("is-active");
                    await clock.run(800);
                    for (var i = 0; i < word.length && clock.alive; i++) {
                        cells[i].classList.add("is-next");
                        await clock.run(300);
                        if (word[i] === "a" && current === "p") {
                            await go("p", "p", "p-p");
                            var item = document.createElement("span");
                            item.className = "lm-chip";
                            item.textContent = "a";
                            stack.appendChild(item);
                            item.animate([{ opacity: 0, transform: "translateY(-24px)" }, { opacity: 1, transform: "none" }], { duration: 380, easing: "cubic-bezier(.2,.7,.2,1)" });
                        } else {
                            if (current === "p") { await go("p", "q", "p-q"); current = "q"; }
                            var top = stack.lastElementChild;
                            if (word[i] !== "b" || !top) { ok = false; break; }
                            await go("q", "q", "q-q");
                            await top.animate([{ opacity: 1 }, { opacity: 0, transform: "translateY(-24px)" }], { duration: 320, fill: "forwards" }).finished;
                            top.remove();
                        }
                        cells[i].classList.remove("is-next");
                        cells[i].classList.add("is-read");
                    }
                    if (!clock.alive) return;
                    if (ok && current === "p") { await go("p", "q", "p-q"); current = "q"; }
                    ok = ok && current === "q" && !stack.children.length;
                    state(current).classList.add(ok ? "is-accept" : "is-reject");
                    verdict.show(ok, ok ? "Accepted" : "Rejected: " + (stack.children.length ? "stack not empty" : "stuck"));
                    await clock.run(2400);
                    await fadeOut(chips);
                }
            };

            var tm = async function (card, clock) {
                var tape = card.querySelector("[data-tape]");
                var head = card.querySelector("[data-head]");
                var stateText = card.querySelector("[data-tm-state]");
                var rule = card.querySelector("[data-rule]");
                var verdict = verdictOf(card);
                var arrows = { R: "→", L: "←", S: "–" };
                var delta = {
                    s: { "0": ["s", "0", "R"], "1": ["s", "1", "R"], "⊔": ["c", "⊔", "L"] },
                    c: { "1": ["c", "0", "L"], "0": ["h", "1", "S"], "⊔": ["h", "1", "S"] }
                };
                var moveHead = function (i) {
                    var cell = tape.children[i];
                    head.style.transform = "translateX(" + cell.offsetLeft + "px)";
                    Array.prototype.forEach.call(tape.children, function (c, k) { c.classList.toggle("is-next", k === i); });
                };
                for (var n = 0; clock.alive; n++) {
                    var word = ["1011", "111", "100"][n % 3];
                    verdict.clear();
                    rule.textContent = "";
                    chipsFor(tape, "⊔" + word + "⊔");
                    var pos = 1;
                    var q = "s";
                    stateText.textContent = q;
                    moveHead(pos);
                    await clock.run(900);
                    while (q !== "h" && clock.alive) {
                        var cell = tape.children[pos];
                        var act = delta[q][cell.textContent];
                        rule.textContent = "δ(" + q + ", " + cell.textContent + ") = (" + act[0] + ", " + act[1] + ", " + arrows[act[2]] + ")";
                        if (act[1] !== cell.textContent) {
                            cell.textContent = act[1];
                            cell.animate([{ transform: "rotateX(90deg)" }, { transform: "none" }], { duration: 380 });
                        }
                        q = act[0];
                        stateText.textContent = q;
                        await clock.run(450);
                        if (act[2] === "R") pos++;
                        if (act[2] === "L") pos--;
                        moveHead(pos);
                        await clock.run(650);
                    }
                    if (!clock.alive) return;
                    var result = Array.prototype.map.call(tape.children, function (c) { return c.textContent; }).join("").replace(/⊔/g, "");
                    verdict.show(true, "Halted: " + word + " + 1 = " + result);
                    await clock.run(2600);
                    await fadeOut(tape);
                }
            };

            var cfg = async function (card, clock) {
                var list = card.querySelector("[data-derivation]");
                var rules = card.querySelectorAll("[data-rule-index]");
                var verdict = verdictOf(card);
                var bodies = ["aSa", "bSb", "a", "b", ""];
                var derivations = [["abba", [0, 1, 4]], ["babab", [1, 0, 3]], ["aba", [0, 3]]];
                var line = function (form, from, length) {
                    var li = document.createElement("li");
                    li.innerHTML = (list.children.length ? '<span class="text-muted">⇒ </span>' : '<span class="text-muted">&nbsp;&nbsp;</span>') +
                        form.split("").map(function (c, k) {
                            var cls = (c === "S" ? "demo-var" : "") + (k >= from && k < from + length ? " demo-new" : "");
                            return '<span class="' + cls + '">' + c + "</span>";
                        }).join("");
                    list.appendChild(li);
                    li.animate([{ opacity: 0, transform: "translateY(6px)" }, { opacity: 1, transform: "none" }], { duration: 350, easing: "cubic-bezier(.2,.7,.2,1)" });
                    return li;
                };
                for (var n = 0; clock.alive; n++) {
                    var d = derivations[n % derivations.length];
                    verdict.clear();
                    list.innerHTML = "";
                    var form = "S";
                    var last = line(form, -1, 0);
                    await clock.run(900);
                    for (var i = 0; i < d[1].length && clock.alive; i++) {
                        var r = d[1][i];
                        var at = form.indexOf("S");
                        rules[r].classList.add("is-used");
                        last.querySelectorAll(".demo-var")[0].classList.add("is-hot");
                        await clock.run(700);
                        form = form.slice(0, at) + bodies[r] + form.slice(at + 1);
                        last = line(form || "e", at, bodies[r].length);
                        await clock.run(650);
                        rules[r].classList.remove("is-used");
                        await clock.run(250);
                    }
                    if (!clock.alive) return;
                    verdict.show(true, d[0] + " ∈ L(G)");
                    await clock.run(2600);
                    await fadeOut(list);
                }
            };

            var demos = { nfa: nfa, pda: pda, tm: tm, cfg: cfg };
            root.querySelectorAll("[data-demo]").forEach(function (card) {
                var clock = motion.clock(card);
                clocks.push(clock);
                if (!motion.reduced()) demos[card.dataset.demo](card, clock);
                else if (card.dataset.demo === "tm") chipsFor(card.querySelector("[data-tape]"), "⊔1011⊔");
                else if (card.dataset.demo === "cfg") card.querySelector("[data-derivation]").innerHTML = "<li>S ⇒ aSa ⇒ abSba ⇒ abba</li>";
            });
            return { dispose: function () { clocks.forEach(function (c) { c.dispose(); }); } };

        }
    }
};

document.addEventListener("DOMContentLoaded", function () { profAlan.motion.watchReveals(); });
