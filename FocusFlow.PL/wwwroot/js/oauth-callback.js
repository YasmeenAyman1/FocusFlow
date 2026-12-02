/* Completes an OAuth sign-in by storing the token returned in the URL fragment. */
(function () {
  "use strict";

  const params = new URLSearchParams(location.hash.replace(/^#/, ""));
  const token = params.get("token");
  const error = params.get("error");
  const next = params.get("next");
  const loading = document.getElementById("oauth-loading");
  const failure = document.getElementById("oauth-failure");
  const message = document.getElementById("oauth-error");

  function fail(text) {
    loading.hidden = true;
    failure.hidden = false;
    message.textContent = text;
  }

  if (error) {
    fail(error);
    return;
  }

  if (!token) {
    fail("We didn't receive a sign-in token. Please try again.");
    return;
  }

  fetch("/api/profile", {
    headers: { Accept: "application/json", Authorization: "Bearer " + token }
  })
    .then((response) => {
      if (!response.ok) throw new Error("profile");
      return response.json();
    })
    .then((profile) => {
      Api.setSession(token, {
        userId: profile.userId,
        name: profile.fullName,
        fullName: profile.fullName,
        email: profile.email,
        profileImageUrl: profile.profileImageUrl
      });
      const target = next && next.startsWith("/") && !next.startsWith("//") ? next : "dashboard.html";
      location.replace(target);
    })
    .catch(() => {
      fail("We couldn't finish signing you in. Please try again.");
    });
})();
