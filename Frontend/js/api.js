/*
 * Merkezi RESTful API İstemcisi
 * Tüm backend haberleşmesi yalnızca bu modül üzerinden gerçekleştirilir.
 */
(function (global) {
  'use strict';

  var TOKEN_STORAGE_KEY = 'yemek_jwt_token';
  var BASE_URL_STORAGE_KEY = 'yemek_api_base_url';

  function resolveApiBaseUrl() {
    if (typeof global.__API_BASE_URL__ === 'string') {
      return global.__API_BASE_URL__.replace(/\/+$/, '');
    }

    try {
      var storedUrl = global.localStorage.getItem(BASE_URL_STORAGE_KEY);
      if (storedUrl) {
        return storedUrl.replace(/\/+$/, '');
      }
    } catch (_) {
      // localStorage erişimi kısıtlı ortamlarda yoksayılır
    }

    if (global.location && (global.location.protocol === 'http:' || global.location.protocol === 'https:')) {
      var port = String(global.location.port || '');
      var staticDevPorts = ['5173', '5500', '3000', '8080', '4173'];
      if (staticDevPorts.indexOf(port) === -1) {
        return '';
      }
    }

    return 'http://localhost:5080';
  }

  function getToken() {
    try {
      return global.localStorage.getItem(TOKEN_STORAGE_KEY) || '';
    } catch (_) {
      return '';
    }
  }

  function setToken(token) {
    try {
      if (token) {
        global.localStorage.setItem(TOKEN_STORAGE_KEY, token);
      } else {
        global.localStorage.removeItem(TOKEN_STORAGE_KEY);
      }
    } catch (_) {
      // localStorage yoksa yoksay
    }
  }

  function clearToken() {
    setToken('');
  }

  function extractErrorMessage(payload, status) {
    if (payload && typeof payload === 'object') {
      var parts = [];
      if (payload.message) {
        parts.push(payload.message);
      }
      if (payload.errors && typeof payload.errors === 'object') {
        Object.keys(payload.errors).forEach(function (field) {
          var fieldErrors = payload.errors[field];
          if (Array.isArray(fieldErrors)) {
            fieldErrors.forEach(function (err) {
              if (err && parts.indexOf(err) === -1) {
                parts.push(err);
              }
            });
          }
        });
      }
      if (parts.length > 0) {
        return parts.join(' ');
      }
      if (payload.title) {
        return payload.title;
      }
    }

    if (status === 401) {
      return 'Oturumunuz geçersiz veya süresi dolmuş. Lütfen tekrar giriş yapın.';
    }
    if (status === 403) {
      return 'Bu işlem için yetkiniz bulunmuyor.';
    }
    if (status === 404) {
      return 'İstenen kayıt bulunamadı.';
    }
    if (status === 409) {
      return 'Bu kayıt zaten mevcut veya başka bir veriyle ilişkili.';
    }
    return 'İstek işlenirken beklenmeyen bir hata oluştu.';
  }

  async function request(path, options) {
    var opts = options || {};
    var baseUrl = resolveApiBaseUrl();
    var url = baseUrl + path;

    var headers = Object.assign(
      {
        Accept: 'application/json'
      },
      opts.headers || {}
    );

    var isFormData = typeof FormData !== 'undefined' && opts.body instanceof FormData;
    if (opts.body !== undefined && !isFormData && !headers['Content-Type']) {
      headers['Content-Type'] = 'application/json';
    }

    var token = getToken();
    if (token && !opts.skipAuth) {
      headers.Authorization = 'Bearer ' + token;
    }

    var response;
    try {
      response = await global.fetch(url, {
        method: opts.method || 'GET',
        headers: headers,
        body: opts.body !== undefined ? (isFormData ? opts.body : JSON.stringify(opts.body)) : undefined
      });
    } catch (_) {
      var networkError = new Error('Sunucuya bağlanılamadı. Lütfen API sunucusunun çalıştığından emin olun.');
      networkError.status = 0;
      throw networkError;
    }

    if (response.status === 204) {
      return null;
    }

    var contentType = response.headers.get('content-type') || '';
    var data = null;
    if (contentType.indexOf('application/json') !== -1) {
      try {
        data = await response.json();
      } catch (_) {
        data = null;
      }
    } else {
      var text = await response.text();
      data = text ? { message: text } : null;
    }

    if (!response.ok) {
      var error = new Error(extractErrorMessage(data, response.status));
      error.status = response.status;
      error.payload = data;
      throw error;
    }

    return data;
  }

  function buildQuery(params) {
    var entries = Object.keys(params || {})
      .filter(function (key) {
        return params[key] !== undefined && params[key] !== null && params[key] !== '';
      })
      .map(function (key) {
        return encodeURIComponent(key) + '=' + encodeURIComponent(String(params[key]));
      });
    return entries.length > 0 ? '?' + entries.join('&') : '';
  }

  var ApiService = {
    getBaseUrl: resolveApiBaseUrl,
    getToken: getToken,
    setToken: setToken,
    clearToken: clearToken,

    // Kimlik Doğrulama
    register: async function (payload) {
      var res = await request('/api/auth/register', {
        method: 'POST',
        body: payload,
        skipAuth: true
      });
      if (res && res.token) {
        setToken(res.token);
      }
      return res;
    },

    login: async function (payload) {
      var res = await request('/api/auth/login', {
        method: 'POST',
        body: payload,
        skipAuth: true
      });
      if (res && res.token) {
        setToken(res.token);
      }
      return res;
    },

    logout: async function () {
      try {
        if (getToken()) {
          await request('/api/auth/logout', { method: 'POST' });
        }
      } finally {
        clearToken();
      }
    },

    getMe: function () {
      return request('/api/auth/me');
    },

    // Kategoriler
    getCategories: function () {
      return request('/api/categories');
    },

    createCategory: function (payload) {
      return request('/api/categories', { method: 'POST', body: payload });
    },

    updateCategory: function (id, payload) {
      return request('/api/categories/' + encodeURIComponent(id), { method: 'PUT', body: payload });
    },

    deleteCategory: function (id) {
      return request('/api/categories/' + encodeURIComponent(id), { method: 'DELETE' });
    },

    // Malzemeler
    getIngredients: function (search) {
      return request('/api/ingredients' + buildQuery({ search: search }));
    },

    createIngredient: function (payload) {
      return request('/api/ingredients', { method: 'POST', body: payload });
    },

    updateIngredient: function (id, payload) {
      return request('/api/ingredients/' + encodeURIComponent(id), { method: 'PUT', body: payload });
    },

    deleteIngredient: function (id) {
      return request('/api/ingredients/' + encodeURIComponent(id), { method: 'DELETE' });
    },

    // Tarifler ve Dolap Eşleştirme
    getRecipes: function (params) {
      return request('/api/recipes' + buildQuery(params || {}));
    },

    getRecipeById: function (id) {
      return request('/api/recipes/' + encodeURIComponent(id));
    },

    matchRecipes: function (ingredientIds) {
      return request('/api/recipes/match', {
        method: 'POST',
        body: { ingredientIds: ingredientIds }
      });
    },

    submitRecipe: function (payload) {
      return request('/api/recipes/submit', { method: 'POST', body: payload });
    },

    updateMyRecipe: function (id, payload) {
      return request('/api/recipes/' + encodeURIComponent(id) + '/mine', {
        method: 'PUT',
        body: payload
      });
    },

    getMyRecipes: function () {
      return request('/api/recipes/mine');
    },

    getPendingRecipes: function () {
      return request('/api/recipes/pending');
    },

    approveRecipe: function (id) {
      return request('/api/recipes/' + encodeURIComponent(id) + '/approve', { method: 'POST' });
    },

    rejectRecipe: function (id) {
      return request('/api/recipes/' + encodeURIComponent(id) + '/reject', { method: 'POST' });
    },

    createRecipe: function (payload) {
      return request('/api/recipes', { method: 'POST', body: payload });
    },

    updateRecipe: function (id, payload) {
      return request('/api/recipes/' + encodeURIComponent(id), { method: 'PUT', body: payload });
    },

    deleteRecipe: function (id) {
      return request('/api/recipes/' + encodeURIComponent(id), { method: 'DELETE' });
    },

    // Favoriler
    getFavorites: function () {
      return request('/api/favorites');
    },

    addFavorite: function (recipeId) {
      return request('/api/favorites/' + encodeURIComponent(recipeId), { method: 'POST' });
    },

    removeFavorite: function (recipeId) {
      return request('/api/favorites/' + encodeURIComponent(recipeId), { method: 'DELETE' });
    },

    // Puan ve Yorumlar
    getReviews: function (recipeId) {
      return request('/api/recipes/' + encodeURIComponent(recipeId) + '/reviews');
    },

    addReview: function (recipeId, payload) {
      return request('/api/recipes/' + encodeURIComponent(recipeId) + '/reviews', {
        method: 'POST',
        body: payload
      });
    },

    deleteReview: function (recipeId, reviewId) {
      return request(
        '/api/recipes/' + encodeURIComponent(recipeId) + '/reviews/' + encodeURIComponent(reviewId),
        { method: 'DELETE' }
      );
    },

    // Alışveriş Not Defteri
    getNotebook: function () {
      return request('/api/notebook');
    },

    addNotebookItem: function (payload) {
      return request('/api/notebook', { method: 'POST', body: payload });
    },

    addMissingFromRecipe: function (recipeId, ingredientIds) {
      var body = { recipeId: recipeId };
      if (Array.isArray(ingredientIds) && ingredientIds.length > 0) {
        body.ingredientIds = ingredientIds;
      }
      return request('/api/notebook/missing-from-recipe', {
        method: 'POST',
        body: body
      });
    },

    toggleNotebookItem: function (id) {
      return request('/api/notebook/' + encodeURIComponent(id) + '/toggle', {
        method: 'PATCH'
      });
    },

    deleteNotebookItem: function (id) {
      return request('/api/notebook/' + encodeURIComponent(id), {
        method: 'DELETE'
      });
    },

    // Günlük Kalori Takipçisi
    getCalories: function (dateStr) {
      return request('/api/calories' + buildQuery({ date: dateStr }));
    },

    addCalorieEntry: function (payload) {
      return request('/api/calories', { method: 'POST', body: payload });
    },

    deleteCalorieEntry: function (id) {
      return request('/api/calories/' + encodeURIComponent(id), { method: 'DELETE' });
    },

    // Görsel Yükleme
    uploadImage: function (file) {
      var formData = new FormData();
      formData.append('file', file);
      return request('/api/uploads/image', {
        method: 'POST',
        body: formData
      });
    },

    // Mutfak Ölçü Dönüştürücü
    convertUnits: function (value, fromUnit, toUnit, ingredientType) {
      return request(
        '/api/tools/convert' +
          buildQuery({
            value: value,
            fromUnit: fromUnit,
            toUnit: toUnit,
            ingredientType: ingredientType
          }),
        { skipAuth: true }
      );
    }
  };

  global.ApiService = ApiService;
})(window);
