export const apiFetch = async (url, options = {}) => {
  const userStr = localStorage.getItem('lifeos_user');
  let token = null;

  if (userStr) {
    try {
      const user = JSON.parse(userStr);
      token = user.token;
    } catch (e) {
      console.error('Failed to parse user from local storage:', e);
    }
  }

  const headers = new Headers(options.headers || {});
  
  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  const newOptions = {
    ...options,
    headers,
  };

  const response = await fetch(url, newOptions);

  if (response.status === 401) {
    // Unauthorized: Token might be expired or invalid
    localStorage.removeItem('lifeos_user');
    
    // Optionally dispatch an event or rely on App.jsx state to redirect
    window.dispatchEvent(new Event('auth_unauthorized'));
    
    // If not on login page, reload to force auth state update
    // Depending on routing setup, a simple reload is easiest to clear state
    // if we don't have a global state manager context readily available.
    // However, App.jsx handles missing user automatically.
  }

  return response;
};
