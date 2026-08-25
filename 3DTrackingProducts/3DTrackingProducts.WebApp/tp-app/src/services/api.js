import axios from "axios";

// The handheld app runs on a device out on the factory floor, not on the machine hosting the API,
// so "localhost" is never the right address there. The base URL is therefore configurable at
// runtime and remembered on the device, with the build-time value as the default.
const STORAGE_KEY = "apiBaseUrl";

const DEFAULT_BASE_URL =
  process.env.VUE_APP_API_BASE_URL || "https://localhost:7168";

export function getApiBaseUrl() {
  return localStorage.getItem(STORAGE_KEY) || DEFAULT_BASE_URL;
}

export function setApiBaseUrl(baseUrl) {
  const trimmed = (baseUrl || "").trim().replace(/\/+$/, "");

  if (trimmed) {
    localStorage.setItem(STORAGE_KEY, trimmed);
  } else {
    localStorage.removeItem(STORAGE_KEY);
  }

  api.defaults.baseURL = `${getApiBaseUrl()}/api`;
  return getApiBaseUrl();
}

const api = axios.create({
  baseURL: `${getApiBaseUrl()}/api`,
  timeout: 8000,
});

// Keep sending whatever token the rest of the app already put on the global axios instance.
api.interceptors.request.use((config) => {
  const token = axios.defaults.headers.common["Authorization"];

  if (token && !config.headers.Authorization) {
    config.headers.Authorization = token;
  }

  return config;
});

export default api;
