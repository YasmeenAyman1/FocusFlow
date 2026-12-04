/* Authenticated shell: navigation, notifications, session banner, TeamHub connection. */
(function () {
  "use strict";

  const page = document.body.dataset.page || "";
  const authMode = document.body.dataset.auth || "required";
  const token = Api.getToken();

  if (authMode === "required" && !token) {
    location.replace("login.html?next=" + encodeURIComponent(location.pathname + location.search));
    return;
  }
  if (authMode === "guest" && token && document.body.dataset.guestRedirect !== "stay") {
    location.replace("dashboard.html");
    return;
  }
  if (authMode === "guest") {
    return;
  }

  const links = [
    { page: "dashboard", href: "dashboard.html", label: "Home" },
    { page: "teams", href: "teams.html", label: "Rooms" },
    { page: "tasks", href: "tasks.html", label: "Progress" },
    { page: "library", href: "library.html", label: "Library" },
    { page: "profile", href: "profile.html", label: "Profile" }
  ];

  const bottomLinks = [
    { page: "dashboard", href: "dashboard.html", label: "Home", icon: "M3 10.5 12 3l9 7.5V21a1 1 0 0 1-1 1h-5v-7H9v7H4a1 1 0 0 1-1-1z" },
    { page: "teams", href: "teams.html", label: "Rooms", icon: "M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8M23 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75" },
    { page: "tasks", href: "tasks.html", label: "Progress", icon: "M3 3v18h18M7 16v-5M12 16V8M17 16v-3" },
    { page: "library", href: "library.html", label: "Library", icon: "M4 19.5A2.5 2.5 0 0 1 6.5 17H20M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z" },
    { page: "profile", href: "profile.html", label: "Profile", icon: "M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2M12 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8" }
  ];

  let currentUser = Api.getUser();
  let notifications = [];
  let unreadCount = 0;
  let notifOpen = false;
  let notifPanel = null;
  let teamConnection = null;
  const bannerSessions = new Map();

  function svg(path, viewBox) {
    const ns = "http://www.w3.org/2000/svg";
    const node = document.createElementNS(ns, "svg");
    node.setAttribute("viewBox", viewBox || "0 0 24 24");
    node.setAttribute("fill", "none");
    node.setAttribute("stroke", "currentColor");
    node.setAttribute("stroke-width", "2");
    node.setAttribute("stroke-linecap", "round");
    node.setAttribute("stroke-linejoin", "round");
    node.setAttribute("aria-hidden", "true");
    const p = document.createElementNS(ns, "path");
    p.setAttribute("d", path);
    node.appendChild(p);
    return node;
  }

  function logo() {
    return UI.el("img", {
      class: "brand-logo",
      src: "images/logo/logo-horizontal.svg",
      alt: "",
      "aria-hidden": "true"
    });
  }

  function buildBottomNav() {
    const nav = UI.el("nav", { class: "bottom-nav", "aria-label": "Mobile navigation" });
    const inner = UI.el("div", { class: "bottom-nav-inner" });
    bottomLinks.forEach((link) => {
      const item = UI.el("a", {
        class: "bottom-nav-link" + (page === link.page ? " active" : ""),
        href: link.href,
        "aria-current": page === link.page ? "page" : null
      });
      const icon = UI.el("span", { class: "bottom-nav-icon", "aria-hidden": "true" });
      icon.appendChild(svg(link.icon));
      item.appendChild(icon);
      item.appendChild(UI.el("span", { text: link.label }));
      inner.appendChild(item);
    });
    nav.appendChild(inner);
    document.body.appendChild(nav);
    document.body.classList.add("has-bottom-nav");
  }

  function buildNav() {
    const placeholder = document.getElementById("app-nav");
    if (!placeholder) return;
    const header = UI.el("header", { class: "topnav" });
    const inner = UI.el("div", { class: "topnav-inner" });
    const brand = UI.el("a", { class: "brand", href: "dashboard.html", "aria-label": "focusflow home" }, [logo()]);
    const nav = UI.el("nav", { class: "nav-links", "aria-label": "Main navigation" });
    links.forEach((link) => {
      nav.appendChild(UI.el("a", {
        class: "nav-link" + (page === link.page ? " active" : ""),
        href: link.href,
        text: link.label,
        "aria-current": page === link.page ? "page" : null
      }));
    });

    const right = UI.el("div", { class: "nav-right" });
    const bell = UI.el("button", { class: "nav-icon-btn", type: "button", id: "notif-toggle", "aria-label": "Notifications", "aria-expanded": "false" });
    bell.appendChild(svg("M18 8a6 6 0 0 0-12 0c0 7-3 9-3 9h18s-3-2-3-9M13.7 21a2 2 0 0 1-3.4 0"));
    const badge = UI.el("span", { class: "nav-badge", id: "notif-badge", hidden: true });
    bell.appendChild(badge);
    const avatarButton = UI.el("button", { class: "nav-avatar", type: "button", id: "nav-avatar", "aria-label": "Open profile" });
    avatarButton.appendChild(UI.avatarElement(currentUser || { name: "You" }, ""));
    avatarButton.addEventListener("click", () => { location.href = "profile.html"; });
    const menuButton = UI.el("button", { class: "nav-toggle", type: "button", id: "nav-toggle", "aria-label": "Open menu", "aria-expanded": "false" });
    menuButton.appendChild(svg("M4 6h16M4 12h16M4 18h16"));
    right.appendChild(bell);
    right.appendChild(avatarButton);
    right.appendChild(menuButton);

    inner.appendChild(brand);
    inner.appendChild(nav);
    inner.appendChild(right);
    header.appendChild(inner);
    placeholder.replaceWith(header);

    const mobile = UI.el("nav", { class: "mobile-menu", id: "mobile-menu", "aria-label": "Mobile navigation" });
    links.forEach((link) => {
      mobile.appendChild(UI.el("a", {
        class: page === link.page ? "active" : "",
        href: link.href,
        text: link.label
      }));
    });
    const logout = UI.el("a", { href: "#", text: "Log out" });
    logout.addEventListener("click", (event) => {
      event.preventDefault();
      logoutUser();
    });
    mobile.appendChild(logout);
    document.body.insertBefore(mobile, header.nextSibling);

    menuButton.addEventListener("click", () => {
      const open = mobile.classList.toggle("open");
      menuButton.setAttribute("aria-expanded", open ? "true" : "false");
    });
    bell.addEventListener("click", (event) => {
      event.stopPropagation();
      toggleNotifications();
    });
    document.addEventListener("click", (event) => {
      if (notifOpen && notifPanel && !notifPanel.contains(event.target) && event.target !== bell) {
        closeNotifications();
      }
    });
    buildBottomNav();
  }

  function logoutUser() {
    if (teamConnection) teamConnection.stop().catch(() => {});
    Api.clearSession();
    location.href = "login.html";
  }

  async function refreshUser() {
    try {
      const profile = await Api.get("/profile");
      currentUser = {
        userId: profile.userId,
        name: profile.fullName,
        fullName: profile.fullName,
        email: profile.email,
        profileImageUrl: profile.profileImageUrl
      };
      Api.setUser(currentUser);
      const button = document.getElementById("nav-avatar");
      if (button) {
        UI.clear(button);
        button.appendChild(UI.avatarElement(currentUser, ""));
      }
    } catch {
      /* API errors are handled globally */
    }
  }

  function ensureNotifPanel() {
    if (notifPanel) return notifPanel;
    notifPanel = UI.el("div", { class: "notif-panel", role: "dialog", "aria-label": "Notifications" });
    const head = UI.el("div", { class: "notif-head" }, [
      UI.el("h3", { text: "Notifications" }),
      (() => {
        const mark = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "Mark all as read" });
        mark.addEventListener("click", async () => {
          try {
            await Api.post("/notifications/read-all");
            notifications = notifications.map((n) => Object.assign({}, n, { isRead: true }));
            unreadCount = 0;
            renderNotifications();
            updateBadge();
          } catch (error) {
            UI.toast(error.message, "error");
          }
        });
        return mark;
      })()
    ]);
    const list = UI.el("div", { class: "notif-list", id: "notif-list" });
    notifPanel.appendChild(head);
    notifPanel.appendChild(list);
    document.body.appendChild(notifPanel);
    return notifPanel;
  }

  function updateBadge() {
    const badge = document.getElementById("notif-badge");
    if (!badge) return;
    if (unreadCount > 0) {
      badge.textContent = unreadCount > 9 ? "9+" : String(unreadCount);
      badge.hidden = false;
    } else {
      badge.hidden = true;
    }
  }

  function notificationLink(notification) {
    if (notification.notifType === "SessionStarted" && notification.referenceId) {
      return "session-room.html?sessionId=" + notification.referenceId;
    }
    if (notification.referenceId) {
      return "team-room.html?teamId=" + notification.referenceId;
    }
    return "teams.html";
  }

  function renderNotifications() {
    const list = document.getElementById("notif-list");
    if (!list) return;
    UI.clear(list);
    if (!notifications.length) {
      list.appendChild(UI.el("div", { class: "notif-empty", text: "You have no notifications yet." }));
      return;
    }
    notifications.forEach((notification) => {
      const item = UI.el("button", {
        class: "notif-item " + (notification.isRead ? "read" : "unread"),
        type: "button"
      });
      item.appendChild(UI.el("span", { class: "notif-dot", "aria-hidden": "true" }));
      const body = UI.el("span", { class: "notif-text" }, [
        UI.el("span", { text: notification.message }),
        UI.el("span", { class: "notif-time", text: UI.relativeTime(notification.createdAt) })
      ]);
      item.appendChild(body);
      item.addEventListener("click", async () => {
        if (!notification.isRead) {
          try {
            await Api.post("/notifications/" + notification.notificationId + "/read");
            notification.isRead = true;
            unreadCount = Math.max(0, unreadCount - 1);
            updateBadge();
          } catch {
            /* navigation is more important */
          }
        }
        location.href = notificationLink(notification);
      });
      list.appendChild(item);
    });
  }

  async function loadNotifications() {
    try {
      notifications = await Api.get("/notifications?unreadOnly=false");
      unreadCount = notifications.filter((n) => !n.isRead).length;
      updateBadge();
      renderNotifications();
    } catch {
      /* non-blocking */
    }
  }

  async function toggleNotifications() {
    const panel = ensureNotifPanel();
    const bell = document.getElementById("notif-toggle");
    if (notifOpen) {
      closeNotifications();
      return;
    }
    notifOpen = true;
    panel.style.display = "block";
    if (bell) bell.setAttribute("aria-expanded", "true");
    await loadNotifications();
  }

  function closeNotifications() {
    notifOpen = false;
    if (notifPanel) notifPanel.style.display = "none";
    const bell = document.getElementById("notif-toggle");
    if (bell) bell.setAttribute("aria-expanded", "false");
  }

  function bannerContainer() {
    let container = document.getElementById("session-banners");
    if (!container) {
      container = UI.el("div", { id: "session-banners" });
      const nav = document.querySelector(".topnav");
      if (nav && nav.parentElement) nav.insertAdjacentElement("afterend", container);
      else document.body.prepend(container);
    }
    return container;
  }

  function showSessionBanner(payload, dismissible) {
    if (!payload || !payload.sessionId) return;
    if (bannerSessions.has(payload.sessionId)) return;
    if (page === "session-room" && String(UI.getParam("sessionId")) === String(payload.sessionId)) return;
    const container = bannerContainer();
    const banner = UI.el("div", { class: "session-banner", role: "status" }, [
      UI.el("span", { text: (payload.startedByName || "Someone") + " started a session" + (payload.teamName ? " in " + payload.teamName : "") + "." }),
      (() => {
        const enter = UI.el("a", { href: "session-room.html?sessionId=" + payload.sessionId, text: "Enter session" });
        return enter;
      })()
    ]);
    if (dismissible) {
      const dismiss = UI.el("button", { type: "button", text: "Dismiss", "aria-label": "Dismiss session banner" });
      dismiss.addEventListener("click", () => {
        bannerSessions.delete(payload.sessionId);
        banner.remove();
      });
      banner.appendChild(dismiss);
    }
    container.appendChild(banner);
    bannerSessions.set(payload.sessionId, banner);
  }

  async function checkActiveSessions() {
    if (page === "session-room" || page === "focus") return;
    try {
      const teams = await Api.get("/teams");
      teams.filter((team) => team.hasActiveSession && team.activeSessionId).slice(0, 2).forEach((team) => {
        showSessionBanner({
          teamId: team.teamId,
          teamName: team.name,
          sessionId: team.activeSessionId,
          startedByName: "A teammate"
        }, true);
      });
    } catch {
      /* non-blocking */
    }
  }

  function connectTeamHub() {
    if (typeof signalR === "undefined" || !Api.getToken()) return;
    teamConnection = new signalR.HubConnectionBuilder()
      .withUrl("/hubs/team", { accessTokenFactory: () => Api.getToken() })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    teamConnection.on("SessionStarted", (payload) => {
      if (payload) showSessionBanner(payload, true);
    });
    teamConnection.on("NotificationReceived", (notification) => {
      if (!notification) return;
      notifications.unshift(notification);
      if (!notification.isRead) unreadCount += 1;
      updateBadge();
      if (notifOpen) renderNotifications();
      UI.toast(notification.message, "info");
    });
    teamConnection.on("MemberJoined", () => { /* team room handles this */ });
    teamConnection.on("JoinRequestReceived", (request) => {
      if (request) UI.toast((request.name || "Someone") + " requested to join your team.", "info");
    });
    teamConnection.onreconnecting(() => {
      const bar = document.getElementById("reconnect-bar");
      if (bar) bar.classList.add("show");
    });
    teamConnection.onreconnected(() => {
      const bar = document.getElementById("reconnect-bar");
      if (bar) bar.classList.remove("show");
    });
    teamConnection.start().catch(() => { /* banner is optional */ });
  }

  buildNav();
  refreshUser();
  loadNotifications();
  checkActiveSessions();
  connectTeamHub();

  window.App = {
    refreshUser,
    loadNotifications,
    logoutUser,
    showSessionBanner,
    get currentUser() { return currentUser; },
    get teamConnection() { return teamConnection; }
  };
})();
