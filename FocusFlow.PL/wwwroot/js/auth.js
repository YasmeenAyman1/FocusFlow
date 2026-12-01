/* Authentication pages: login, signup, verification, forgot/reset password. */
(function () {
  "use strict";

  const page = document.body.dataset.page;

  function showError(form, message) {
    UI.showFormError(form, message);
  }

  function validateEmail(value) {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);
  }

  function passwordScore(value) {
    let score = 0;
    if (value.length >= 8) score++;
    if (/[A-Z]/.test(value) && /[a-z]/.test(value)) score++;
    if (/\d/.test(value)) score++;
    if (/[^A-Za-z0-9]/.test(value)) score++;
    return score;
  }

  function wirePasswordMeter(input, meter) {
    if (!input || !meter) return;
    const fill = meter.querySelector("span");
    input.addEventListener("input", () => {
      const score = passwordScore(input.value);
      const pct = Math.min(100, score * 25);
      fill.style.width = pct + "%";
      fill.style.background = score <= 1 ? "var(--c-danger)" : score === 2 ? "var(--c-medium)" : "var(--c-success)";
    });
  }

  if (page === "login") {
    const form = document.getElementById("login-form");
    const submit = document.getElementById("login-submit");
    if (UI.getParam("expired")) {
      UI.showFormError(form, "Your session expired. Please log in again.");
    }
    if (UI.getParam("deleted")) {
      UI.showFormError(form, "Your account has been deleted. You can sign up again at any time.");
    }
    form.addEventListener("submit", async (event) => {
      event.preventDefault();
      UI.clearFormError(form);
      const email = document.getElementById("email");
      const password = document.getElementById("password");
      if (!validateEmail(email.value.trim())) {
        UI.showFieldError(email, "Enter a valid email address.");
        email.focus();
        return;
      }
      if (!password.value) {
        UI.showFieldError(password, "Enter your password.");
        password.focus();
        return;
      }
      UI.setLoading(submit, true, "Logging in…");
      try {
        const result = await Api.post("/auth/login", { email: email.value.trim(), password: password.value });
        Api.setSession(result.token, result.user);
        const next = UI.getParam("next");
        location.href = next && next.startsWith("/") ? next : "dashboard.html";
      } catch (error) {
        if (error.code === "email_not_verified") {
          showError(form, "Please verify your email before logging in. Check your inbox or resend the verification link below.");
          const resend = document.getElementById("resend-link");
          if (resend) {
            resend.hidden = false;
            resend.onclick = async (e) => {
              e.preventDefault();
              try {
                await Api.post("/auth/resend-verification", { email: email.value.trim() });
                UI.toast("Verification email sent.", "success");
              } catch (err) {
                UI.toast(err.message, "error");
              }
            };
          }
        } else {
          showError(form, error.message);
        }
        UI.setLoading(submit, false);
      }
    });
  }

  if (page === "signup") {
    const form = document.getElementById("signup-form");
    const submit = document.getElementById("signup-submit");
    const password = document.getElementById("password");
    wirePasswordMeter(password, document.getElementById("password-meter"));
    form.addEventListener("submit", async (event) => {
      event.preventDefault();
      UI.clearFormError(form);
      const name = document.getElementById("fullName");
      const email = document.getElementById("email");
      const confirm = document.getElementById("confirmPassword");
      let ok = true;
      if (name.value.trim().length < 2) {
        UI.showFieldError(name, "Enter your full name.");
        ok = false;
      }
      if (!validateEmail(email.value.trim())) {
        UI.showFieldError(email, "Enter a valid email address.");
        ok = false;
      }
      if (password.value.length < 8) {
        UI.showFieldError(password, "Use at least 8 characters.");
        ok = false;
      }
      if (confirm.value !== password.value) {
        UI.showFieldError(confirm, "Passwords do not match.");
        ok = false;
      }
      if (!ok) return;
      UI.setLoading(submit, true, "Creating account…");
      try {
        await Api.post("/auth/signup", {
          fullName: name.value.trim(),
          email: email.value.trim(),
          password: password.value
        });
        form.hidden = true;
        const panel = document.getElementById("check-email");
        panel.hidden = false;
        document.getElementById("check-email-address").textContent = email.value.trim();
        const resend = document.getElementById("resend-verification");
        resend.addEventListener("click", async () => {
          UI.setLoading(resend, true, "Sending…");
          try {
            await Api.post("/auth/resend-verification", { email: email.value.trim() });
            UI.toast("Verification email sent.", "success");
          } catch (error) {
            UI.toast(error.message, "error");
          } finally {
            UI.setLoading(resend, false);
          }
        });
      } catch (error) {
        showError(form, error.message);
        UI.setLoading(submit, false);
      }
    });
  }

  if (page === "verify") {
    const token = UI.getParam("token");
    const loading = document.getElementById("verify-loading");
    const success = document.getElementById("verify-success");
    const failure = document.getElementById("verify-failure");
    const resendForm = document.getElementById("resend-form");
    async function verify() {
      if (!token) {
        loading.hidden = true;
        failure.hidden = false;
        return;
      }
      try {
        await Api.post("/auth/verify-email", { token });
        loading.hidden = true;
        success.hidden = false;
      } catch (error) {
        loading.hidden = true;
        failure.hidden = false;
        document.getElementById("verify-error").textContent = error.message;
      }
    }
    verify();
    resendForm.addEventListener("submit", async (event) => {
      event.preventDefault();
      const email = document.getElementById("resend-email");
      if (!validateEmail(email.value.trim())) {
        UI.showFieldError(email, "Enter a valid email address.");
        return;
      }
      const button = resendForm.querySelector("button[type=submit]");
      UI.setLoading(button, true, "Sending…");
      try {
        await Api.post("/auth/resend-verification", { email: email.value.trim() });
        UI.toast("If the address is registered, a new link is on its way.", "success");
      } catch (error) {
        UI.toast(error.message, "error");
      } finally {
        UI.setLoading(button, false);
      }
    });
  }

  if (page === "forgot") {
    const form = document.getElementById("forgot-form");
    const submit = document.getElementById("forgot-submit");
    form.addEventListener("submit", async (event) => {
      event.preventDefault();
      UI.clearFormError(form);
      const email = document.getElementById("email");
      if (!validateEmail(email.value.trim())) {
        UI.showFieldError(email, "Enter a valid email address.");
        return;
      }
      UI.setLoading(submit, true, "Sending…");
      try {
        await Api.post("/auth/forgot-password", { email: email.value.trim() });
        form.hidden = true;
        const panel = document.getElementById("forgot-sent");
        panel.hidden = false;
        document.getElementById("forgot-address").textContent = email.value.trim();
      } catch (error) {
        showError(form, error.message);
        UI.setLoading(submit, false);
      }
    });
  }

  if (page === "reset") {
    const form = document.getElementById("reset-form");
    const submit = document.getElementById("reset-submit");
    const token = UI.getParam("token");
    const password = document.getElementById("newPassword");
    const confirm = document.getElementById("confirmPassword");
    wirePasswordMeter(password, document.getElementById("password-meter"));
    if (!token) {
      form.hidden = true;
      document.getElementById("reset-invalid").hidden = false;
    }
    form.addEventListener("submit", async (event) => {
      event.preventDefault();
      UI.clearFormError(form);
      if (password.value.length < 8) {
        UI.showFieldError(password, "Use at least 8 characters.");
        return;
      }
      if (password.value !== confirm.value) {
        UI.showFieldError(confirm, "Passwords do not match.");
        return;
      }
      UI.setLoading(submit, true, "Saving…");
      try {
        await Api.post("/auth/reset-password", { token, newPassword: password.value });
        form.hidden = true;
        document.getElementById("reset-done").hidden = false;
      } catch (error) {
        showError(form, error.message);
        UI.setLoading(submit, false);
      }
    });
  }
})();
