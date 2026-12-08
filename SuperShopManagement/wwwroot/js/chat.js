(function () {
    const box = document.getElementById("chatBox");
    if (!box) return;

    const fab = document.getElementById("chatFab");
    const log = document.getElementById("chatLog");
    const input = document.getElementById("chatText");
    const send = document.getElementById("chatSend");
    const storeKey = "mf_chat_" + (box.dataset.who || "guest");
    let history = [];
    let busy = false;

    try {
        const raw = JSON.parse(sessionStorage.getItem(storeKey) || "[]");
        history = Array.isArray(raw)
            ? raw.filter(x => x && (x.role === "user" || x.role === "model") && typeof x.text === "string").slice(-20)
            : [];
    } catch (e) { history = []; }

    function save() {
        try { sessionStorage.setItem(storeKey, JSON.stringify(history.slice(-20))); } catch (e) { }
    }

    function add(kind, text) {
        const element = document.createElement("div");
        element.className = "chat-msg " + kind;
        element.textContent = text;
        log.appendChild(element);
        log.scrollTop = log.scrollHeight;
        return element;
    }

    function render() {
        log.replaceChildren();
        add("bot", "Hi! Ask me about our products, prices, stock or your orders.");
        history.forEach(h => add(h.role === "user" ? "me" : "bot", h.text));
    }

    async function ask() {
        const text = input.value.trim();
        if (!text || busy) return;
        busy = true;
        send.disabled = true;
        input.value = "";
        add("me", text);
        const wait = add("bot", "Typing...");

        try {
            const token = document.querySelector('#chatToken input[name="__RequestVerificationToken"]').value;
            const response = await fetch(box.dataset.url, {
                method: "POST",
                headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
                body: JSON.stringify({ message: text, history: history.slice(-6) })
            });
            const data = response.ok ? await response.json() : null;
            wait.remove();
            if (data && data.ok) {
                add("bot", data.reply);
                history.push({ role: "user", text }, { role: "model", text: data.reply });
                save();
            } else {
                add("warn", data?.message || "Something went wrong. Please try again.");
            }
        } catch (e) {
            wait.remove();
            add("warn", "Something went wrong. Please try again.");
        }

        busy = false;
        send.disabled = false;
        input.focus();
    }

    function open(show) {
        box.hidden = !show;
        if (show) { render(); input.focus(); }
    }

    fab.addEventListener("click", () => open(box.hidden));
    document.getElementById("chatClose").addEventListener("click", () => open(false));
    send.addEventListener("click", ask);
    input.addEventListener("keydown", e => {
        if (e.key === "Enter") { e.preventDefault(); ask(); }
    });
})();
