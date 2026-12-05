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

        // A clock that only advances while the element is on screen and the tab is visible. Each session
        // can be stopped on its own, so a slide's run ends the moment the user moves to another slide.
        clock: function (root) {
            var c = { alive: true, visible: true };
            var io = new IntersectionObserver(function (entries) { c.visible = entries[0].isIntersecting; });
            io.observe(root);
            c.session = function () {
                var s = { alive: true };
                s.live = function () { return s.alive && c.alive; };
                s.run = function (ms, onFrame) {
                    return new Promise(function (resolve) {
                        var elapsed = 0;
                        var last = performance.now();
                        var tick = function (now) {
                            if (!s.live()) return resolve();
                            if (c.visible && !document.hidden) elapsed += now - last;
                            last = now;
                            var t = Math.min(elapsed / ms, 1);
                            if (onFrame) onFrame(t);
                            if (t >= 1) resolve(); else requestAnimationFrame(tick);
                        };
                        requestAnimationFrame(tick);
                    });
                };
                return s;
            };
            c.dispose = function () { c.alive = false; io.disconnect(); };
            return c;
        },

        // The landing page carousel: each slide plays one input, then the next slide comes in.
        carousel: function (root) {
            var motion = profAlan.motion;
            var clock = motion.clock(root);
            var track = root.querySelector("[data-track]");
            var slides = root.querySelectorAll("[data-demo]");
            var reduced = motion.reduced();
            var index = 0;
            var visits = Array.prototype.map.call(slides, function () { return 0; });
            var session = null;
            var timer = 0;

            var ease = function (t) { return t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2; };
            var pop = [{ opacity: 0, transform: "scale(.6)" }, { opacity: 1, transform: "scale(1.08)", offset: 0.6 }, { transform: "scale(1)" }];
            var bump = function (el) { el.animate([{ transform: "scale(1.18)" }, { transform: "scale(1)" }], { duration: 420, easing: "cubic-bezier(.34,1.56,.64,1)" }); };
            var chipsFor = function (box, word) {
                box.getAnimations().forEach(function (a) { a.cancel(); });
                box.innerHTML = word.split("").map(function (c) { return '<span class="lm-chip">' + c + "</span>"; }).join("");
                Array.prototype.forEach.call(box.children, function (cell, i) {
                    cell.animate([{ opacity: 0, transform: "translateY(8px)" }, { opacity: 1, transform: "none" }],
                        { duration: 350, delay: i * 70, easing: "cubic-bezier(.2,.7,.2,1)", fill: "backwards" });
                });
                return box.children;
            };
            var reset = function (card) {
                card.querySelectorAll("[data-state]").forEach(function (s) { s.classList.remove("is-active", "is-accept", "is-reject"); });
                card.querySelectorAll("[data-edge]").forEach(function (e) { e.classList.remove("is-hot"); });
                card.querySelectorAll("circle.lm-token:not([data-token])").forEach(function (t) { t.remove(); });
                card.querySelectorAll("[data-token]").forEach(function (t) { t.style.opacity = "0"; });
                var v = card.querySelector("[data-verdict]");
                v.className = "lm-verdict";
                v.textContent = "";
            };
            var verdict = function (card, ok, text) {
                var v = card.querySelector("[data-verdict]");
                v.textContent = text || (ok ? "Accepted" : "Rejected");
                v.className = "lm-verdict " + (ok ? "is-accept" : "is-reject");
                v.animate(pop, { duration: 500, easing: "cubic-bezier(.2,.7,.2,1)" });
            };
            var travel = function (s, token, path, ms) {
                var length = path.getTotalLength();
                token.style.opacity = "1";
                path.classList.add("is-hot");
                return s.run(ms, function (t) {
                    var p = path.getPointAtLength(ease(t) * length);
                    token.setAttribute("cx", p.x);
                    token.setAttribute("cy", p.y);
                }).then(function () { token.style.opacity = "0"; path.classList.remove("is-hot"); });
            };
            var finish = async function (card, s, ok, text) {
                if (!s.live()) return;
                verdict(card, ok, text);
                await s.run(2400);
            };

            var dfa = async function (card, s, n) {
                var svg = card.querySelector("svg");
                var delta = JSON.parse(card.getAttribute("data-delta"));
                var words = JSON.parse(card.getAttribute("data-words"));
                var finals = card.getAttribute("data-final").split(",");
                var token = svg.querySelector("[data-token]");
                var state = function (name) { return svg.querySelector('[data-state="' + name + '"]'); };
                if (n === 0) {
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
                    await s.run(1700);
                }
                var word = words[n % words.length];
                var cells = chipsFor(card.querySelector("[data-chips]"), word);
                var current = "q0";
                state(current).classList.add("is-active");
                await s.run(700);
                for (var i = 0; i < word.length && s.live(); i++) {
                    cells[i].classList.add("is-next");
                    await s.run(300);
                    var move = delta[current][word[i]];
                    state(current).classList.remove("is-active");
                    await travel(s, token, svg.querySelector('[data-edge="' + move[0] + '"]'), 760);
                    cells[i].classList.remove("is-next");
                    cells[i].classList.add("is-read");
                    current = move[1];
                    state(current).classList.add("is-active");
                    bump(state(current));
                }
                if (!s.live()) return;
                var ok = finals.indexOf(current) >= 0;
                state(current).classList.add(ok ? "is-accept" : "is-reject");
                await finish(card, s, ok);
            };

            // Arrows read whole strings, as in Δ ⊆ K × Σ* × K: a dot rests partway along an arrow until its string is read.
            var nfa = async function (card, s, n) {
                var svg = card.querySelector("svg");
                var info = card.querySelector("[data-set]");
                var arrows = [{ id: "q0-q0", from: "q0", to: "q0", read: "a" }, { id: "q0-q0", from: "q0", to: "q0", read: "b" }, { id: "q0-q1", from: "q0", to: "q1", read: "ab" }];
                var state = function (name) { return svg.querySelector('[data-state="' + name + '"]'); };
                var word = ["bab", "aba", "aab"][n % 3];
                var cells = chipsFor(card.querySelector("[data-chips]"), word);
                var branches = [{ at: "q0", path: [["q0", word]] }];
                var mark = function () {
                    var states = branches.filter(function (b) { return b.at; }).map(function (b) { return b.at; })
                        .filter(function (q, k, all) { return all.indexOf(q) === k; }).sort();
                    svg.querySelectorAll("[data-state]").forEach(function (g) { g.classList.toggle("is-active", states.indexOf(g.dataset.state) >= 0); });
                    info.textContent = "states {" + states.join(", ") + "}";
                };
                var dot = function (edge, from, to) {
                    var token = document.createElementNS("http://www.w3.org/2000/svg", "circle");
                    token.setAttribute("r", "5");
                    token.setAttribute("class", "lm-token");
                    svg.appendChild(token);
                    var path = svg.querySelector('[data-edge="' + edge + '"]');
                    var length = path.getTotalLength();
                    token.style.opacity = "1";
                    path.classList.add("is-hot");
                    return s.run(760, function (t) {
                        var p = path.getPointAtLength((from + (to - from) * ease(t)) * length);
                        token.setAttribute("cx", p.x);
                        token.setAttribute("cy", p.y);
                    }).then(function () { path.classList.remove("is-hot"); return token; });
                };
                mark();
                await s.run(800);
                for (var i = 0; i < word.length && s.live(); i++) {
                    var c = word[i];
                    cells[i].classList.add("is-next");
                    await s.run(300);
                    svg.querySelectorAll("circle.lm-token").forEach(function (t) { t.remove(); });
                    var next = [];
                    var moves = [];
                    branches.forEach(function (b) {
                        if (b.at) {
                            arrows.filter(function (e) { return e.from === b.at && e.read[0] === c; }).forEach(function (e) {
                                var done = e.read.length === 1;
                                var nb = done ? { at: e.to, path: b.path.concat([[e.to, word.slice(i + 1)]]) } : { arrow: e, k: 1, path: b.path };
                                next.push(nb);
                                moves.push([e.id, 0, done ? 1 : 1 / e.read.length, nb]);
                            });
                        } else if (b.arrow.read[b.k] === c) {
                            var k = b.k + 1;
                            var finished = k === b.arrow.read.length;
                            var nb2 = finished ? { at: b.arrow.to, path: b.path.concat([[b.arrow.to, word.slice(i + 1)]]) } : { arrow: b.arrow, k: k, path: b.path };
                            next.push(nb2);
                            moves.push([b.arrow.id, b.k / b.arrow.read.length, k / b.arrow.read.length, nb2]);
                        }
                    });
                    branches.forEach(function (b) {
                        if (b.at && !arrows.some(function (e) { return e.from === b.at && e.read[0] === c; })) state(b.at).animate([{ opacity: 1 }, { opacity: 0.25 }, { opacity: 1 }], { duration: 700 });
                    });
                    svg.querySelectorAll("[data-state]").forEach(function (g) { g.classList.remove("is-active"); });
                    var tokens = await Promise.all(moves.map(function (m) { return dot(m[0], m[1], m[2]); }));
                    if (!s.live()) return;
                    tokens.forEach(function (t, k) { if (moves[k][3].at) t.remove(); });
                    branches = next;
                    mark();
                    branches.forEach(function (b) { if (b.at) bump(state(b.at)); });
                    cells[i].classList.remove("is-next");
                    cells[i].classList.add("is-read");
                }
                if (!s.live()) return;
                svg.querySelectorAll("circle.lm-token").forEach(function (t) { t.remove(); });
                var win = branches.filter(function (b) { return b.at === "q1"; })[0];
                if (win) {
                    state("q1").classList.add("is-accept");
                    info.textContent = win.path.map(function (p) { return "(" + p[0] + ", " + (p[1] || "e") + ")"; }).join(" ⊢ ");
                }
                await finish(card, s, !!win);
            };

            var pda = async function (card, s, n) {
                var svg = card.querySelector("svg");
                var stack = card.querySelector("[data-stack]");
                var config = card.querySelector("[data-config]");
                var token = svg.querySelector("[data-token]");
                var state = function (name) { return svg.querySelector('[data-state="' + name + '"]'); };
                var delta = { s: { a: ["s-s", "s", "", "a"], b: ["s-f", "f", "a", ""] }, f: { b: ["f-f", "f", "a", ""] } };
                var word = ["aabb", "aab", "abb"][n % 3];
                var contents = function () { return Array.prototype.map.call(stack.children, function (c) { return c.textContent; }).join(""); };
                var show = function (q, rest) { config.textContent = "(" + q + ", " + (rest || "e") + ", " + (contents() || "e") + ")"; };
                stack.innerHTML = "";
                var cells = chipsFor(card.querySelector("[data-chips]"), word);
                var current = "s";
                var stuck = false;
                state("s").classList.add("is-active");
                show(current, word);
                await s.run(800);
                for (var i = 0; i < word.length && s.live(); i++) {
                    cells[i].classList.add("is-next");
                    await s.run(300);
                    var move = (delta[current] || {})[word[i]];
                    if (!move || (move[2] && contents()[0] !== move[2])) { stuck = true; break; }
                    state(current).classList.remove("is-active");
                    await travel(s, token, svg.querySelector('[data-edge="' + move[0] + '"]'), 700);
                    if (!s.live()) return;
                    current = move[1];
                    state(current).classList.add("is-active");
                    bump(state(current));
                    if (move[2]) {
                        var top = stack.firstElementChild;
                        await top.animate([{ opacity: 1 }, { opacity: 0, transform: "translateX(24px)" }], { duration: 320, fill: "forwards" }).finished;
                        top.remove();
                    }
                    if (move[3]) {
                        var item = document.createElement("span");
                        item.className = "lm-chip";
                        item.textContent = move[3];
                        stack.prepend(item);
                        item.animate([{ opacity: 0, transform: "translateY(-16px)" }, { opacity: 1, transform: "none" }], { duration: 380, easing: "cubic-bezier(.2,.7,.2,1)" });
                    }
                    cells[i].classList.remove("is-next");
                    cells[i].classList.add("is-read");
                    show(current, word.slice(i + 1));
                }
                if (!s.live()) return;
                var ok = !stuck && !stack.children.length;
                state(current).classList.add(ok ? "is-accept" : "is-reject");
                await finish(card, s, ok, ok ? "Accepted" : "Rejected: " + (stuck ? "no move" : "stack not empty"));
            };

            var tm = async function (card, s, n) {
                var tape = card.querySelector("[data-tape]");
                var head = card.querySelector("[data-head]");
                var stateText = card.querySelector("[data-tm-state]");
                var rule = card.querySelector("[data-rule]");
                var delta = {
                    s: { "#": ["c", "L"] },
                    c: { "1": ["z", "0"], "0": ["r", "1"], "#": ["r", "1"] },
                    z: { "0": ["c", "L"] },
                    r: { "0": ["r", "R"], "1": ["r", "R"], "#": ["h", "#"] }
                };
                var moveHead = function (i) {
                    head.style.transform = "translateX(" + tape.children[i].offsetLeft + "px)";
                    Array.prototype.forEach.call(tape.children, function (c, k) { c.classList.toggle("is-next", k === i); });
                };
                var word = ["1011", "1001", "0111"][n % 3];
                rule.textContent = "";
                chipsFor(tape, "#" + word + "#");
                var pos = word.length + 1;
                var q = "s";
                stateText.textContent = q;
                // The head starts on the last # of #w#, so it is placed there without sliding in.
                head.style.transition = "none";
                moveHead(pos);
                void head.offsetWidth;
                head.style.transition = "";
                await s.run(900);
                while (q !== "h" && s.live()) {
                    var cell = tape.children[pos];
                    var act = delta[q][cell.textContent];
                    rule.textContent = "δ(" + q + ", " + cell.textContent + ") = (" + act[0] + ", " + act[1] + ")";
                    q = act[0];
                    stateText.textContent = q;
                    if (act[1] === "L" || act[1] === "R") {
                        pos += act[1] === "L" ? -1 : 1;
                        moveHead(pos);
                    } else if (act[1] !== cell.textContent) {
                        cell.textContent = act[1];
                        cell.animate([{ transform: "rotateX(90deg)" }, { transform: "none" }], { duration: 380 });
                    }
                    await s.run(800);
                }
                if (!s.live()) return;
                var result = Array.prototype.map.call(tape.children, function (c) { return c.textContent; }).join("").replace(/#/g, "");
                await finish(card, s, true, "Halted: " + word + " + 1 = " + result);
            };

            var cfg = async function (card, s, n) {
                var list = card.querySelector("[data-derivation]");
                var rules = card.querySelectorAll("[data-rule-index]");
                var bodies = ["aSa", "bSb", "a", "b", ""];
                var d = [["abba", [0, 1, 4]], ["babab", [1, 0, 3]], ["aba", [0, 3]]][n % 3];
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
                rules.forEach(function (r) { r.classList.remove("is-used"); });
                list.innerHTML = "";
                var form = "S";
                var last = line(form, -1, 0);
                await s.run(900);
                for (var i = 0; i < d[1].length && s.live(); i++) {
                    var r = d[1][i];
                    var at = form.indexOf("S");
                    rules[r].classList.add("is-used");
                    last.querySelector(".demo-var").classList.add("is-hot");
                    await s.run(700);
                    if (!s.live()) return;
                    form = form.slice(0, at) + bodies[r] + form.slice(at + 1);
                    last = line(form || "e", at, bodies[r].length);
                    await s.run(650);
                    rules[r].classList.remove("is-used");
                    await s.run(250);
                }
                await finish(card, s, true, d[0] + " ∈ L(G)");
            };

            var demos = { dfa: dfa, nfa: nfa, pda: pda, tm: tm, cfg: cfg };

            var show = function (i) {
                index = (i + slides.length) % slides.length;
                track.style.transform = "translateX(" + (-100 * index) + "%)";
                slides.forEach(function (slide, k) { slide.inert = k !== index; });
            };
            var cycle = async function () {
                var s = session = clock.session();
                var card = slides[index];
                reset(card);
                await demos[card.dataset.demo](card, s, visits[index]++);
                if (!s.live()) return;
                show(index + 1);
                timer = setTimeout(cycle, 650);
            };
            var go = function (i) {
                if (session) session.alive = false;
                clearTimeout(timer);
                show(i);
                if (!reduced) timer = setTimeout(cycle, 650);
            };

            root.querySelector("[data-prev]").addEventListener("click", function () { go(index - 1); });
            root.querySelector("[data-next]").addEventListener("click", function () { go(index + 1); });

            show(0);
            if (!reduced) cycle();
            else {
                var cells = chipsFor(root.querySelector("[data-tape]"), "#1011#");
                cells[cells.length - 1].classList.add("is-next");
                var still = root.querySelector('[data-demo="tm"] [data-head]');
                still.style.left = "auto";
                still.style.right = "0";
                root.querySelector("[data-derivation]").innerHTML = "<li>S ⇒ aSa ⇒ abSba ⇒ abba</li>";
                root.querySelector('[data-demo="dfa"] [data-state="q0"]').classList.add("is-active");
            }

            return { dispose: function () { clearTimeout(timer); if (session) session.alive = false; clock.dispose(); } };
        }
    }
};

document.addEventListener("DOMContentLoaded", function () { profAlan.motion.watchReveals(); });
