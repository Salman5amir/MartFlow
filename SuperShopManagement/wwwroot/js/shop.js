// Used by every storefront page. The cart lives in the browser and holds ONLY
// product ids and quantities. Prices always come from the server.
(function () {
    const KEY = "mf_cart_v1";

    window.esc = window.esc || function (value) {
        const d = document.createElement("div");
        d.textContent = value == null ? "" : String(value);
        return d.innerHTML;
    };

    window.showAlert = window.showAlert || function (message, type) {
        const box = document.getElementById("alertBox");
        if (!box) return;
        box.innerHTML = message
            ? '<div class="alert alert-' + (type || "success") + ' alert-dismissible fade show" role="alert">' +
            esc(message) + '<button type="button" class="btn-close" data-bs-dismiss="alert"></button></div>'
            : "";
    };

    window.toast = function (message, kind) {
        let box = document.getElementById("toastBox");
        if (!box) {
            box = document.createElement("div");
            box.id = "toastBox";
            box.className = "toast-box";
            document.body.appendChild(box);
        }
        const el = document.createElement("div");
        el.className = "toast-msg " + (kind || "ok");
        el.textContent = message;
        box.appendChild(el);
        setTimeout(function () { el.remove(); }, 2800);
    };

    window.statusBadge = function (s) {
        const map = {
            Pending: "bg-warning text-dark", Confirmed: "bg-info text-dark",
            Completed: "bg-success", Cancelled: "bg-secondary"
        };
        return '<span class="badge ' + (map[s] || "bg-secondary") + '">' + esc(s) + '</span>';
    };

    const Cart = {
        get: function () {
            try {
                const raw = JSON.parse(localStorage.getItem(KEY) || "[]");
                return Array.isArray(raw)
                    ? raw.filter(function (x) { return Number.isInteger(x.id) && Number.isInteger(x.qty) && x.qty > 0; })
                    : [];
            } catch (e) { return []; }
        },
        save: function (items) {
            try { localStorage.setItem(KEY, JSON.stringify(items)); } catch (e) { }
            Cart.updateBadge();
        },
        // returns false when nothing was added because of the stock limit
        add: function (id, qty, max) {
            const items = Cart.get();
            const line = items.find(function (x) { return x.id === id; });
            const current = line ? line.qty : 0;
            let next = current + qty;
            let capped = false;
            if (max && next > max) { next = max; capped = true; }
            if (next === current) return false;
            if (line) line.qty = next; else items.push({ id: id, qty: next });
            Cart.save(items);
            return !capped;
        },
        setQty: function (id, qty) {
            let items = Cart.get();
            if (qty < 1) items = items.filter(function (x) { return x.id !== id; });
            else items.forEach(function (x) { if (x.id === id) x.qty = qty; });
            Cart.save(items);
        },
        remove: function (id) {
            Cart.save(Cart.get().filter(function (x) { return x.id !== id; }));
        },
        clear: function () { Cart.save([]); },
        count: function () { return Cart.get().reduce(function (s, x) { return s + x.qty; }, 0); },
        updateBadge: function () {
            const n = Cart.count();
            document.querySelectorAll("[data-cart-count]").forEach(function (el) {
                el.textContent = n;
                el.style.display = n > 0 ? "" : "none";
            });
        }
    };

    window.Cart = Cart;
    document.addEventListener("DOMContentLoaded", Cart.updateBadge);
})();