/* Focus Flow API client. Token is kept in localStorage; every call is same-origin. */
(function () {
  "use strict";

  const TOKEN_KEY = "ff_token";
  const USER_KEY = "ff_user";

  class ApiError extends Error {
    constructor(message, status, code, details) {
      super(message);
      this.name = "ApiError";
      this.status = status;
      this.code = code;
      this.details = details;
    }
  }

  function getToken() {
    return localStorage.getItem(TOKEN_KEY);
  }

  function setSession(token, user) {
    localStorage.setItem(TOKEN_KEY, token);
    localStorage.setItem(USER_KEY, JSON.stringify(user));
  }

  function getUser() {
    try {
      return JSON.parse(localStorage.getItem(USER_KEY) || "null");
    } catch {
      return null;
    }
  }

  function setUser(user) {
    localStorage.setItem(USER_KEY, JSON.stringify(user));
  }

  function clearSession() {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
  }

  async function parseError(response) {
    let payload = null;
    try {
      payload = await response.json();
    } catch {
      /* empty body */
    }
    const message =
      (payload && (payload.message || payload.error)) ||
      (response.status === 401 ? "Please log in again." : "Something went wrong. Please try again.");
    return new ApiError(message, response.status, payload && payload.error, payload && payload.details);
  }

  async function request(path, options = {}) {
    const headers = Object.assign({ Accept: "application/json" }, options.headers || {});
    const token = getToken();
    if (token) headers.Authorization = "Bearer " + token;

    let body = options.body;
    if (body !== undefined && body !== null && !(body instanceof FormData)) {
      headers["Content-Type"] = "application/json";
      body = JSON.stringify(body);
    }

    let response;
    try {
      response = await fetch("/api" + path, {
        method: options.method || "GET",
        headers,
        body,
        signal: options.signal
      });
    } catch (error) {
      if (error.name === "AbortError") throw error;
      throw new ApiError("Cannot reach the server. Check your connection and try again.", 0, "network_error");
    }

    if (response.status === 401 && !options.allowUnauthorized) {
      clearSession();
      if (!location.pathname.endsWith("login.html") && !location.pathname.endsWith("index.html")) {
        location.replace("login.html?expired=1");
      }
      throw await parseError(response);
    }

    if (!response.ok) {
      throw await parseError(response);
    }

    if (response.status === 204) return null;
    const type = response.headers.get("content-type") || "";
    if (type.includes("application/json")) return response.json();
    return response;
  }

  async function upload(path, formData, onProgress) {
    return new Promise((resolve, reject) => {
      const xhr = new XMLHttpRequest();
      xhr.open("POST", "/api" + path);
      const token = getToken();
      if (token) xhr.setRequestHeader("Authorization", "Bearer " + token);
      xhr.responseType = "text";
      if (onProgress) {
        xhr.upload.onprogress = (event) => {
          if (event.lengthComputable) onProgress(Math.round((event.loaded / event.total) * 100));
        };
      }
      xhr.onload = () => {
        let payload = null;
        try {
          payload = xhr.responseText ? JSON.parse(xhr.responseText) : null;
        } catch {
          /* non-json */
        }
        if (xhr.status >= 200 && xhr.status < 300) {
          resolve(payload);
        } else if (xhr.status === 401) {
          clearSession();
          location.replace("login.html?expired=1");
          reject(new ApiError("Please log in again.", 401, "unauthorized"));
        } else {
          reject(new ApiError(
            (payload && (payload.message || payload.error)) || "Upload failed.",
            xhr.status,
            payload && payload.error,
            payload && payload.details
          ));
        }
      };
      xhr.onerror = () => reject(new ApiError("Cannot reach the server.", 0, "network_error"));
      xhr.send(formData);
    });
  }

  async function fetchBlob(path) {
    const headers = {};
    const token = getToken();
    if (token) headers.Authorization = "Bearer " + token;
    const response = await fetch("/api" + path, { headers, cache: "no-store" });
    if (!response.ok) throw await parseError(response);
    return response.blob();
  }

  window.Api = {
    ApiError,
    getToken,
    getUser,
    setUser,
    setSession,
    clearSession,
    request,
    upload,
    fetchBlob,
    get: (path, options) => request(path, Object.assign({ method: "GET" }, options)),
    post: (path, body, options) => request(path, Object.assign({ method: "POST", body }, options)),
    put: (path, body, options) => request(path, Object.assign({ method: "PUT", body }, options)),
    patch: (path, body, options) => request(path, Object.assign({ method: "PATCH", body }, options)),
    del: (path, options) => request(path, Object.assign({ method: "DELETE" }, options))
  };
})();
