(() => {
  "use strict";

  const csrfToken = document.querySelector('meta[name="csrf-token"]')?.getAttribute("content") ?? "";
  const loginUrl = (returnUrl) => "/account/login?returnUrl=" + encodeURIComponent(returnUrl);

  function setBadge(count) {
    const badge = document.getElementById("bpCartBadge");
    if (!badge) return;
    badge.textContent = String(count);
    badge.classList.toggle("is-hidden", !(count > 0));
  }

  function toast(message) {
    if (!message) return;
    const existing = document.querySelector(".bp-toast");
    if (existing) existing.remove();

    const el = document.createElement("div");
    el.className = "bp-toast";
    el.textContent = message;
    document.body.appendChild(el);
    setTimeout(() => el.remove(), 4000);
  }

  async function postForm(url, payload) {
    const body = new FormData();
    Object.entries(payload).forEach(([key, value]) => body.append(key, value));

    const response = await fetch(url, {
      method: "POST",
      body,
      credentials: "same-origin",
      headers: { RequestVerificationToken: csrfToken }
    });

    if (response.status === 401 || response.redirected) {
      window.location.href = loginUrl(window.location.pathname + window.location.search);
      return null;
    }

    if (!response.ok) {
      toast("That did not work. Please refresh the page and try again.");
      return null;
    }

    return response.json();
  }

  async function addToCart(bookId, quantity = 1) {
    const data = await postForm("/cart/add", { bookId, quantity });
    if (!data) return;

    setBadge(data.cartCount);
    if (data.success) {
      toast("Added to your cart.");
    } else {
      toast(data.message);
    }
  }

  async function setQuantity(bookId, quantity) {
    const data = await postForm("/cart/set-quantity", { bookId, quantity });
    if (!data) return;

    setBadge(data.cartCount);

    if (data.quantity === 0) {
      window.location.reload();
      return;
    }

    const quantityEl = document.getElementById(`qty-${bookId}`);
    if (quantityEl) quantityEl.textContent = data.quantity;

    const lineTotalEl = document.getElementById(`line-total-${bookId}`);
    if (lineTotalEl) lineTotalEl.textContent = data.lineTotal;

    const subtotalEl = document.getElementById("cart-subtotal");
    if (subtotalEl) subtotalEl.textContent = data.subtotal;

    const shippingEl = document.getElementById("cart-shipping");
    if (shippingEl) shippingEl.textContent = data.shipping;

    const totalEl = document.getElementById("cart-total");
    if (totalEl) totalEl.textContent = data.total;

    if (!data.success && data.message) toast(data.message);
  }

  function currentQuantity(bookId) {
    const el = document.getElementById(`qty-${bookId}`);
    return el ? parseInt(el.textContent.trim(), 10) || 1 : 1;
  }

  function wireCartButtons() {
    document.addEventListener("click", (event) => {
      const addButton = event.target.closest("[data-add-to-cart]");
      if (addButton) {
        event.preventDefault();
        addToCart(Number(addButton.dataset.addToCart));
        return;
      }

      const decrease = event.target.closest("[data-cart-dec]");
      if (decrease) {
        const bookId = Number(decrease.dataset.cartDec);
        setQuantity(bookId, currentQuantity(bookId) - 1);
        return;
      }

      const increase = event.target.closest("[data-cart-inc]");
      if (increase) {
        const bookId = Number(increase.dataset.cartInc);
        setQuantity(bookId, currentQuantity(bookId) + 1);
      }
    });
  }

  function wireBookDetails() {
    const root = document.getElementById("bpBookRoot");
    if (!root) return;

    let quantity = 1;
    const label = document.getElementById("bpQtyLbl");

    root.querySelector("[data-bp-dec]")?.addEventListener("click", () => {
      quantity = Math.max(1, quantity - 1);
      if (label) label.textContent = quantity;
    });

    root.querySelector("[data-bp-inc]")?.addEventListener("click", () => {
      quantity = Math.min(99, quantity + 1);
      if (label) label.textContent = quantity;
    });

    document.getElementById("bpDetailAdd")?.addEventListener("click", (event) => {
      event.preventDefault();
      const bookId = Number(event.currentTarget.dataset.id);
      addToCart(bookId, quantity);
    });

    const tabs = root.querySelectorAll("[data-bp-tab]");
    const description = document.getElementById("tab-content-description");
    const details = document.getElementById("tab-content-details");

    tabs.forEach((tab) => {
      tab.addEventListener("click", () => {
        tabs.forEach((other) => other.classList.remove("is-active"));
        tab.classList.add("is-active");

        const showDescription = tab.dataset.bpTab === "description";
        if (description) description.style.display = showDescription ? "block" : "none";
        if (details) details.style.display = showDescription ? "none" : "block";
      });
    });
  }

  function boot() {
    wireCartButtons();
    wireBookDetails();
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", boot);
  } else {
    boot();
  }
})();
