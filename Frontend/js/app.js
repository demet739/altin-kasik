/*
 * Altın Kaşık — Ana Uygulama Kontrolcüsü
 * Tüm veri akışını yalnızca window.ApiService üzerinden yönetir.
 */
(function (global) {
  'use strict';

  var state = {
    currentUser: null,
    activeSection: 'catalog',
    categories: [],
    ingredients: [],
    recipesPage: { items: [], totalCount: 0, page: 1, pageSize: 12, totalPages: 1 },
    allRecipesList: [],
    catalogFilter: {
      categoryId: '',
      search: '',
      page: 1,
      pageSize: 12
    },
    selectedFridgeIds: new Set(),
    fridgeSearch: '',
    currentDetailRecipe: null,
    currentDetailServings: 1,
    currentRecipeSteps: [],
    currentStepIndex: 0,
    recipeCompleted: false,
    completionRating: 5,
    myRecipes: [],
    pendingRecipes: [],
    activeAdminTab: 'recipes'
  };

  var searchDebounceTimer = null;
  var myRecipesPollTimer = null;
  var previousMyRecipeStatuses = {};

  // Yardımcı Araçlar
  function escapeHtml(value) {
    if (value === null || value === undefined) {
      return '';
    }
    return String(value)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function isSafeImageUrl(url) {
    if (!url || typeof url !== 'string') {
      return false;
    }
    var trimmed = url.trim();
    if (/^https?:\/\//i.test(trimmed)) {
      return true;
    }
    if (trimmed.indexOf('..') !== -1) {
      return false;
    }
    if (trimmed.charAt(0) === '/' && trimmed.charAt(1) !== '/') {
      return true;
    }
    return /^assets\/[a-zA-Z0-9._\-\/]+$/.test(trimmed);
  }

  function getLocalTodayDate() {
    var now = new Date();
    var year = now.getFullYear();
    var month = String(now.getMonth() + 1).padStart(2, '0');
    var day = String(now.getDate()).padStart(2, '0');
    return year + '-' + month + '-' + day;
  }

  function formatQuantity(qty) {
    var num = Number(qty);
    if (!Number.isFinite(num)) {
      return '0';
    }
    var rounded = Math.round(num * 100) / 100;
    return rounded.toLocaleString('tr-TR', { maximumFractionDigits: 2 });
  }

  function isAdmin() {
    return Boolean(
      state.currentUser &&
      Array.isArray(state.currentUser.roles) &&
      state.currentUser.roles.indexOf('Admin') !== -1
    );
  }

  function showToast(message, type) {
    var container = document.getElementById('toast-container');
    if (!container) {
      return;
    }
    var toast = document.createElement('div');
    toast.className = 'toast ' + (type === 'error' ? 'toast-error' : type === 'success' ? 'toast-success' : '');
    toast.textContent = message;
    container.appendChild(toast);

    global.setTimeout(function () {
      if (toast.parentNode) {
        toast.parentNode.removeChild(toast);
      }
    }, 3800);
  }

  function buildPlaceholderSvg(title) {
    var safeTitle = escapeHtml(title || 'Altın Kaşık');
    return (
      '<img src="assets/fallback-recipe.svg" alt="' +
      safeTitle +
      ' — yedek görsel" class="recipe-fallback-img" />'
    );
  }

  function renderVisualMarkup(imageUrl, title, isDetail) {
    var safeTitle = escapeHtml(title || 'Tarif');
    var loadingAttr = isDetail ? '' : ' loading="lazy"';
    if (isSafeImageUrl(imageUrl)) {
      var trimmed = imageUrl.trim();
      var resolved = trimmed.charAt(0) === '/' ? trimmed.slice(1) : trimmed;
      var src = /^https?:\/\//i.test(trimmed) ? trimmed : resolved;
      return (
        '<img src="' +
        escapeHtml(src) +
        '" alt="' +
        safeTitle +
        '"' +
        loadingAttr +
        ' onerror="this.onerror=null;this.style.display=\'none\';var fb=this.nextElementSibling;if(fb)fb.style.display=\'flex\';" />' +
        '<span class="recipe-fallback-wrap" style="display:none;">' +
        buildPlaceholderSvg(title) +
        '</span>'
      );
    }
    return '<span class="recipe-fallback-wrap">' + buildPlaceholderSvg(title) + '</span>';
  }

  function parseInstructionSteps(rawInstructions) {
    var text = String(rawInstructions || '').trim();
    if (!text) {
      return ['Hazırlanış bilgisi henüz eklenmemiş.'];
    }

    var lines = text
      .split(/\r?\n+/)
      .map(function (line) { return line.trim(); })
      .filter(function (line) { return line.length > 0; });

    // Tek satırda "1. ... 2. ... 3. ..." şeklinde yazılmış tarifleri de böl
    if (lines.length === 1 && /\s\d+[.)]\s/.test(lines[0])) {
      var inlineParts = lines[0]
        .split(/(?=\b\d+[.)]\s)/)
        .map(function (part) { return part.trim(); })
        .filter(function (part) { return part.length > 0; });
      if (inlineParts.length > 1) {
        lines = inlineParts;
      }
    }

    return lines.map(function (line) {
      return line
        .replace(/^(?:adım\s*\d+\s*[:.\-–)]\s*)/i, '')
        .replace(/^\d+\s*[.)\-–]\s+/, '')
        .replace(/^[\-*•]\s+/, '')
        .trim();
    }).filter(function (line) {
      return line.length > 0;
    });
  }

  function renderInstructionStepper() {
    var steps = state.currentRecipeSteps;
    if (!Array.isArray(steps) || steps.length === 0) {
      steps = ['Hazırlanış bilgisi henüz eklenmemiş.'];
      state.currentRecipeSteps = steps;
    }

    var badgeEl = document.getElementById('detail-step-count-badge');
    var previewEl = document.getElementById('detail-first-step-preview');
    var launchBtn = document.getElementById('open-cooking-page-btn');

    if (badgeEl) {
      badgeEl.textContent = steps.length + ' adım';
    }
    if (previewEl) {
      previewEl.textContent =
        'İlk adım: ' + steps[0] + ' — Tüm adımları büyük, odaklanmış görünümde yeni sayfada takip edin.';
    }
    if (launchBtn && state.currentDetailRecipe) {
      launchBtn.setAttribute('href', 'cook.html?id=' + encodeURIComponent(state.currentDetailRecipe.id));
    }
  }

  // Modal Yönetimi
  function openModal(id) {
    var modal = document.getElementById(id);
    if (!modal) {
      return;
    }
    modal.classList.remove('hidden');
    document.body.style.overflow = 'hidden';
  }

  function closeModal(id) {
    var modal = document.getElementById(id);
    if (!modal) {
      return;
    }
    modal.classList.add('hidden');
    if (id === 'recipe-modal' && global.KitchenTimer) {
      global.KitchenTimer.pause();
    }
    var anyOpen = document.querySelector('.modal:not(.hidden)');
    if (!anyOpen) {
      document.body.style.overflow = '';
    }
  }

  function openAuthModal(mode) {
    switchAuthTab(mode === 'register' ? 'register' : 'login');
    openModal('auth-modal');
  }

  function switchAuthTab(mode) {
    var loginTab = document.getElementById('tab-login-btn');
    var regTab = document.getElementById('tab-register-btn');
    var loginForm = document.getElementById('login-form');
    var regForm = document.getElementById('register-form');
    var titleEl = document.getElementById('auth-modal-title');
    var loginErr = document.getElementById('login-error');
    var regErr = document.getElementById('register-error');

    if (loginErr) loginErr.classList.add('hidden');
    if (regErr) regErr.classList.add('hidden');

    if (mode === 'register') {
      loginTab.classList.remove('active');
      regTab.classList.add('active');
      loginForm.classList.add('hidden');
      regForm.classList.remove('hidden');
      titleEl.textContent = 'Yeni Hesap Oluşturun';
    } else {
      regTab.classList.remove('active');
      loginTab.classList.add('active');
      regForm.classList.add('hidden');
      loginForm.classList.remove('hidden');
      titleEl.textContent = 'Hesabınıza Giriş Yapın';
    }
  }

  // Bölüm Gezinme Yönetimi
  function navigateToSection(sectionName) {
    if (sectionName === 'admin' && !isAdmin()) {
      showToast('Admin paneli yalnızca yönetici rolündeki kullanıcılar içindir.', 'error');
      sectionName = 'catalog';
    }

    state.activeSection = sectionName;

    document.querySelectorAll('.page-section').forEach(function (sec) {
      sec.classList.remove('active');
    });
    var target = document.getElementById('section-' + sectionName);
    if (target) {
      target.classList.add('active');
    }

    document.querySelectorAll('.main-nav .nav-link').forEach(function (btn) {
      btn.classList.toggle('active', btn.getAttribute('data-section') === sectionName);
    });

    // Mobil menüyü kapat
    var mainNav = document.getElementById('main-nav');
    var toggleBtn = document.getElementById('mobile-menu-toggle');
    if (mainNav) mainNav.classList.remove('open');
    if (toggleBtn) toggleBtn.setAttribute('aria-expanded', 'false');

    if (sectionName !== 'my-recipes') {
      stopMyRecipesPolling();
    }

    if (sectionName === 'notebook') {
      loadNotebook();
    } else if (sectionName === 'calories') {
      loadCalories();
    } else if (sectionName === 'favorites') {
      loadFavorites();
    } else if (sectionName === 'my-recipes') {
      loadMyRecipes();
    } else if (sectionName === 'admin' && isAdmin()) {
      loadAdminData();
    }
  }

  // Kimlik Doğrulama Arayüz Güncellemesi
  function updateAuthUI() {
    var guestPanel = document.getElementById('auth-guest-actions');
    var userPanel = document.getElementById('auth-user-panel');
    var displayNameEl = document.getElementById('user-display-name');
    var roleBadgeEl = document.getElementById('user-role-badge');
    var navAdminBtn = document.getElementById('nav-admin-btn');
    var adminSection = document.getElementById('section-admin');

    var loggedIn = Boolean(state.currentUser);
    guestPanel.classList.toggle('hidden', loggedIn);
    userPanel.classList.toggle('hidden', !loggedIn);

    if (loggedIn) {
      displayNameEl.textContent = state.currentUser.fullName || state.currentUser.email || 'Kullanıcı';
      var roles = Array.isArray(state.currentUser.roles) ? state.currentUser.roles : ['User'];
      var primaryRole = roles.indexOf('Admin') !== -1 ? 'Admin' : (roles[0] || 'User');
      roleBadgeEl.textContent = primaryRole;
      roleBadgeEl.classList.toggle('is-admin', primaryRole === 'Admin');
    }

    var adminUser = isAdmin();
    navAdminBtn.classList.toggle('hidden', !adminUser);
    adminSection.classList.toggle('hidden', !adminUser);

    if (!adminUser && state.activeSection === 'admin') {
      navigateToSection('catalog');
    }

    syncAuthGates();
    if (adminUser) {
      refreshPendingCountBadge();
    } else {
      updatePendingBadges(0);
    }
  }

  function updatePendingBadges(count) {
    var safeCount = Math.max(0, Number(count) || 0);
    var navBadge = document.getElementById('nav-admin-pending-badge');
    var tabBadge = document.getElementById('admin-pending-count');
    var summaryEl = document.getElementById('admin-pending-summary-text');

    if (navBadge) {
      navBadge.textContent = String(safeCount);
      navBadge.classList.toggle('hidden', safeCount === 0);
    }
    if (tabBadge) {
      tabBadge.textContent = String(safeCount);
    }
    if (summaryEl) {
      summaryEl.textContent = safeCount + ' bekleyen';
    }
  }

  async function refreshPendingCountBadge() {
    if (!isAdmin()) {
      updatePendingBadges(0);
      return;
    }
    try {
      var list = await global.ApiService.getPendingRecipes();
      state.pendingRecipes = Array.isArray(list) ? list : [];
      updatePendingBadges(state.pendingRecipes.length);
    } catch (_) {
      // Sessiz yedek
    }
  }

  function syncAuthGates() {
    var loggedIn = Boolean(state.currentUser);

    var nbGate = document.getElementById('notebook-auth-gate');
    var nbWork = document.getElementById('notebook-workspace');
    if (nbGate && nbWork) {
      nbGate.classList.toggle('hidden', loggedIn);
      nbWork.classList.toggle('hidden', !loggedIn);
    }

    var calGate = document.getElementById('calories-auth-gate');
    var calWork = document.getElementById('calories-workspace');
    if (calGate && calWork) {
      calGate.classList.toggle('hidden', loggedIn);
      calWork.classList.toggle('hidden', !loggedIn);
    }

    var favGate = document.getElementById('favorites-auth-gate');
    var favWork = document.getElementById('favorites-workspace');
    if (favGate && favWork) {
      favGate.classList.toggle('hidden', loggedIn);
      favWork.classList.toggle('hidden', !loggedIn);
    }

    var myGate = document.getElementById('my-recipes-auth-gate');
    var myWork = document.getElementById('my-recipes-workspace');
    if (myGate && myWork) {
      myGate.classList.toggle('hidden', loggedIn);
      myWork.classList.toggle('hidden', !loggedIn);
    }

    var isDetailPublished = !state.currentDetailRecipe || state.currentDetailRecipe.isApproved !== false;
    var revForm = document.getElementById('review-form');
    var revHint = document.getElementById('review-auth-hint');
    if (revForm && revHint) {
      if (!isDetailPublished) {
        revForm.classList.add('hidden');
        revHint.textContent = 'Bu tarif henüz onaylanmadığı için yorum ve puanlama kapalıdır.';
        revHint.classList.remove('hidden');
      } else {
        revForm.classList.toggle('hidden', !loggedIn);
        revHint.textContent = 'Puan vermek ve yorum yazmak için giriş yapmalısınız.';
        revHint.classList.toggle('hidden', loggedIn);
      }
    }
  }

  async function bootstrapAuth() {
    if (!global.ApiService.getToken()) {
      state.currentUser = null;
      updateAuthUI();
      return;
    }

    try {
      state.currentUser = await global.ApiService.getMe();
    } catch (_) {
      global.ApiService.clearToken();
      state.currentUser = null;
    }
    updateAuthUI();
  }

  // Veri Yükleyiciler
  async function loadCategories() {
    try {
      var list = await global.ApiService.getCategories();
      state.categories = Array.isArray(list) ? list : [];
      renderCategoryPills();
      populateAdminCategorySelect();
      updateHeroStats();
    } catch (err) {
      showToast(err.message || 'Kategoriler yüklenemedi.', 'error');
    }
  }

  async function loadIngredients() {
    try {
      var list = await global.ApiService.getIngredients();
      state.ingredients = Array.isArray(list) ? list : [];
      populateIngredientsDatalist();
      renderFridgeChips();
      updateHeroStats();
    } catch (err) {
      showToast(err.message || 'Malzemeler yüklenemedi.', 'error');
    }
  }

  function populateIngredientsDatalist() {
    var dl = document.getElementById('ingredients-datalist');
    if (!dl) return;
    dl.innerHTML = state.ingredients
      .map(function (ing) {
        return '<option value="' + escapeHtml(ing.name) + '"></option>';
      })
      .join('');
  }

  async function loadRecipesCatalog() {
    var statusEl = document.getElementById('catalog-status');
    try {
      var res = await global.ApiService.getRecipes({
        categoryId: state.catalogFilter.categoryId,
        search: state.catalogFilter.search,
        page: state.catalogFilter.page,
        pageSize: state.catalogFilter.pageSize
      });

      var items = Array.isArray(res) ? res : (res && (res.items || res.data)) || [];
      state.recipesPage = {
        items: items,
        totalCount: res && typeof res.totalCount === 'number' ? res.totalCount : items.length,
        page: res && typeof res.page === 'number' ? res.page : 1,
        pageSize: res && typeof res.pageSize === 'number' ? res.pageSize : 12,
        totalPages: res && typeof res.totalPages === 'number' ? res.totalPages : 1
      };

      if (statusEl) {
        statusEl.classList.toggle('hidden', items.length > 0);
        if (items.length === 0) {
          statusEl.textContent = 'Aramanızla eşleşen tarif bulunamadı.';
        }
      }

      renderRecipeGrid('recipe-grid', items);
      renderPagination();
      updateHeroStats();
    } catch (err) {
      showToast(err.message || 'Tarifler yüklenemedi.', 'error');
    }
  }

  async function loadAllRecipesForSelect() {
    try {
      var res = await global.ApiService.getRecipes({ page: 1, pageSize: 100 });
      var items = Array.isArray(res) ? res : (res && (res.items || res.data)) || [];
      state.allRecipesList = items;
      populateCalorieRecipeSelect();
    } catch (_) {
      // Sessiz yedek
    }
  }

  function updateHeroStats() {
    var recipeCountEl = document.getElementById('stat-recipe-count');
    var catCountEl = document.getElementById('stat-category-count');
    var ingCountEl = document.getElementById('stat-ingredient-count');

    if (recipeCountEl) {
      recipeCountEl.textContent = String(state.recipesPage.totalCount || state.allRecipesList.length || 0);
    }
    if (catCountEl) {
      catCountEl.textContent = String(state.categories.length);
    }
    if (ingCountEl) {
      ingCountEl.textContent = String(state.ingredients.length);
    }
  }

  // Katalog Render İşlemleri
  function renderCategoryPills() {
    var container = document.getElementById('category-filter-pills');
    if (!container) {
      return;
    }

    var activeId = String(state.catalogFilter.categoryId || '');
    var html =
      '<button type="button" class="pill-btn ' +
      (activeId === '' ? 'active' : '') +
      '" data-category-id="">Tümü</button>';

    state.categories.forEach(function (cat) {
      var isAct = String(cat.id) === activeId;
      html +=
        '<button type="button" class="pill-btn ' +
        (isAct ? 'active' : '') +
        '" data-category-id="' +
        escapeHtml(cat.id) +
        '">' +
        escapeHtml(cat.name) +
        '</button>';
    });

    container.innerHTML = html;
  }

  function createRecipeCardHtml(recipe) {
    var totalTime = (Number(recipe.prepTimeMinutes) || 0) + (Number(recipe.cookTimeMinutes) || 0);
    var ratingText = Number(recipe.averageRating || 0).toFixed(1);
    var isFav = Boolean(recipe.isFavorite);

    return (
      '<article class="recipe-card" data-recipe-id="' +
      escapeHtml(recipe.id) +
      '">' +
      '<div class="recipe-card-media">' +
      renderVisualMarkup(recipe.imageUrl, recipe.title) +
      '<span class="recipe-card-cat">' +
      escapeHtml(recipe.categoryName || 'Türk Mutfağı') +
      '</span>' +
      '<button type="button" class="fav-toggle-btn ' +
      (isFav ? 'is-fav' : '') +
      '" data-fav-recipe-id="' +
      escapeHtml(recipe.id) +
      '" data-is-fav="' +
      (isFav ? '1' : '0') +
      '" aria-label="Favori durumunu değiştir" title="' +
      (isFav ? 'Favorilerden çıkar' : 'Favorilere ekle') +
      '">' +
      (isFav ? '♥' : '♡') +
      '</button>' +
      '</div>' +
      '<div class="recipe-card-body">' +
      '<h3 class="recipe-card-title">' +
      escapeHtml(recipe.title) +
      '</h3>' +
      '<p class="recipe-card-desc">' +
      escapeHtml(recipe.description) +
      '</p>' +
      '<div class="recipe-meta-row">' +
      '<span class="meta-pill">' +
      escapeHtml(recipe.caloriesPerServing) +
      ' kcal/porsiyon</span>' +
      '<span class="meta-pill">' +
      escapeHtml(totalTime) +
      ' dk</span>' +
      '<span class="meta-pill">★ ' +
      escapeHtml(ratingText) +
      ' (' +
      escapeHtml(recipe.reviewCount || 0) +
      ')</span>' +
      '</div>' +
      '</div>' +
      '<div class="recipe-card-footer">' +
      '<button type="button" class="btn btn-primary btn-sm btn-block" data-open-recipe="' +
      escapeHtml(recipe.id) +
      '">Tarifi İncele</button>' +
      '</div>' +
      '</article>'
    );
  }

  function renderRecipeGrid(containerId, recipes) {
    var grid = document.getElementById(containerId);
    if (!grid) {
      return;
    }
    if (!recipes || recipes.length === 0) {
      grid.innerHTML = '';
      return;
    }
    grid.innerHTML = recipes.map(createRecipeCardHtml).join('');
  }

  function renderPagination() {
    var bar = document.getElementById('catalog-pagination');
    if (!bar) {
      return;
    }
    var page = state.recipesPage.page;
    var totalPages = state.recipesPage.totalPages || 1;
    if (totalPages <= 1) {
      bar.classList.add('hidden');
      bar.innerHTML = '';
      return;
    }

    bar.classList.remove('hidden');
    bar.innerHTML =
      '<button type="button" class="btn btn-outline btn-sm" id="page-prev-btn" ' +
      (page <= 1 ? 'disabled' : '') +
      '>← Önceki</button>' +
      '<span>Sayfa <strong>' +
      escapeHtml(page) +
      '</strong> / ' +
      escapeHtml(totalPages) +
      '</span>' +
      '<button type="button" class="btn btn-outline btn-sm" id="page-next-btn" ' +
      (page >= totalPages ? 'disabled' : '') +
      '>Sonraki →</button>';
  }

  // Tarif Detayı & Porsiyon Ölçekleme & Yorumlar
  async function openRecipeDetail(recipeId) {
    try {
      var detail = await global.ApiService.getRecipeById(recipeId);
      state.currentDetailRecipe = detail;
      state.currentDetailServings = Math.max(1, Number(detail.servings) || 1);
      state.currentRecipeSteps = parseInstructionSteps(detail.instructions);
      state.currentStepIndex = 0;
      state.recipeCompleted = false;

      renderRecipeDetailModal();
      if (global.KitchenTimer) {
        var timerMins = Number(detail.cookTimeMinutes) || Number(detail.prepTimeMinutes) || 15;
        global.KitchenTimer.prefillMinutes(timerMins);
      }
      openModal('recipe-modal');
    } catch (err) {
      showToast(err.message || 'Tarif detayı yüklenemedi.', 'error');
    }
  }

  function renderRecipeDetailModal() {
    var recipe = state.currentDetailRecipe;
    if (!recipe) {
      return;
    }

    var baseServings = Math.max(1, Number(recipe.servings) || 1);
    var currentServings = state.currentDetailServings;
    var ratio = currentServings / baseServings;

    document.getElementById('detail-category').textContent = recipe.categoryName || 'Türk Mutfağı';
    document.getElementById('detail-title').textContent = recipe.title;
    document.getElementById('detail-description').textContent = recipe.description || '';
    document.getElementById('detail-prep').textContent = (recipe.prepTimeMinutes || 0) + ' dk';
    document.getElementById('detail-cook').textContent = (recipe.cookTimeMinutes || 0) + ' dk';
    document.getElementById('detail-rating').textContent = Number(recipe.averageRating || 0).toFixed(1) + ' ★';
    document.getElementById('detail-current-servings').textContent = String(currentServings);
    document.getElementById('detail-kcal-per-serving').textContent = (recipe.caloriesPerServing || 0) + ' kcal';
    document.getElementById('detail-kcal-total').textContent =
      Math.round((recipe.caloriesPerServing || 0) * currentServings) + ' kcal';
    renderInstructionStepper();

    var visualEl = document.getElementById('detail-visual');
    visualEl.innerHTML = renderVisualMarkup(recipe.imageUrl, recipe.title, true);

    var approvalBadge = document.getElementById('detail-approval-badge');
    var detailNoteEl = document.getElementById('detail-review-note');
    if (approvalBadge) {
      if (recipe.approvalStatus && recipe.approvalStatus !== 'Approved') {
        approvalBadge.textContent = recipe.approvalStatusLabel || (recipe.approvalStatus === 'Rejected' ? 'Reddedildi' : 'Beklemede');
        approvalBadge.className = 'status-badge ' + (recipe.approvalStatus === 'Rejected' ? 'is-rejected' : 'is-pending');
      } else {
        approvalBadge.className = 'status-badge hidden';
      }
    }
    if (detailNoteEl) {
      if (recipe.approvalStatus && recipe.approvalStatus !== 'Approved' && recipe.reviewNote) {
        detailNoteEl.textContent = recipe.reviewNote;
        detailNoteEl.className = 'detail-review-note ' + (recipe.approvalStatus === 'Rejected' ? 'is-rejected' : 'is-pending');
      } else {
        detailNoteEl.className = 'detail-review-note hidden';
      }
    }

    var favBtn = document.getElementById('detail-fav-btn');
    var isPublished = recipe.isApproved !== false;
    favBtn.textContent = recipe.isFavorite ? '♥ Favorilerden Çıkar' : '♡ Favorilere Ekle';
    favBtn.classList.toggle('btn-primary', Boolean(recipe.isFavorite));
    favBtn.classList.toggle('btn-outline', !recipe.isFavorite);
    favBtn.classList.toggle('hidden', !isPublished);

    // Malzemeleri porsiyona göre ölçekle
    var ingList = document.getElementById('detail-ingredients-list');
    var ingredients = Array.isArray(recipe.ingredients) ? recipe.ingredients : [];
    if (ingredients.length === 0) {
      ingList.innerHTML = '<li>Malzeme bilgisi bulunmuyor.</li>';
    } else {
      ingList.innerHTML = ingredients
        .map(function (ing) {
          var scaledQty = formatQuantity(Number(ing.quantity) * ratio);
          var noteText = ing.notes ? ' (' + escapeHtml(ing.notes) + ')' : '';
          return (
            '<li>' +
            '<span><strong>' +
            escapeHtml(ing.ingredientName) +
            '</strong>' +
            noteText +
            '</span>' +
            '<span>' +
            escapeHtml(scaledQty) +
            ' ' +
            escapeHtml(ing.unit) +
            '</span>' +
            '</li>'
          );
        })
        .join('');
    }

    renderReviewsList(recipe.reviews || []);
    syncAuthGates();
  }

  function renderReviewsList(reviews) {
    var listEl = document.getElementById('detail-reviews-list');
    if (!listEl) {
      return;
    }

    if (!reviews || reviews.length === 0) {
      listEl.innerHTML = '<li class="muted-note">Henüz değerlendirme yapılmamış. İlk yorumu siz yazın!</li>';
      return;
    }

    listEl.innerHTML = reviews
      .map(function (rev) {
        var canDelete =
          isAdmin() || (state.currentUser && String(state.currentUser.id) === String(rev.userId));
        var stars = '★'.repeat(Math.max(1, Math.min(5, Number(rev.rating) || 5)));
        var dateLabel = rev.createdAtUtc
          ? new Date(rev.createdAtUtc).toLocaleDateString('tr-TR')
          : '';

        return (
          '<li class="review-item">' +
          '<div class="review-item-head">' +
          '<div><strong>' +
          escapeHtml(rev.userFullName || 'Kullanıcı') +
          '</strong> <span class="review-stars">' +
          escapeHtml(stars) +
          '</span></div>' +
          '<div><small class="muted-note">' +
          escapeHtml(dateLabel) +
          '</small>' +
          (canDelete
            ? ' <button type="button" class="btn btn-danger btn-sm" data-delete-review-id="' +
              escapeHtml(rev.id) +
              '">Sil</button>'
            : '') +
          '</div>' +
          '</div>' +
          '<p>' +
          escapeHtml(rev.comment) +
          '</p>' +
          '</li>'
        );
      })
      .join('');
  }

  async function toggleFavorite(recipeId, currentlyFav) {
    if (!state.currentUser) {
      showToast('Favorilere eklemek için lütfen giriş yapın.', 'error');
      openAuthModal('login');
      return;
    }

    try {
      if (currentlyFav) {
        await global.ApiService.removeFavorite(recipeId);
        showToast('Tarif favorilerden çıkarıldı.', 'success');
      } else {
        await global.ApiService.addFavorite(recipeId);
        showToast('Tarif favorilerinize eklendi.', 'success');
      }

      if (state.currentDetailRecipe && Number(state.currentDetailRecipe.id) === Number(recipeId)) {
        state.currentDetailRecipe.isFavorite = !currentlyFav;
        renderRecipeDetailModal();
      }

      await loadRecipesCatalog();
      if (state.activeSection === 'favorites') {
        await loadFavorites();
      }
    } catch (err) {
      showToast(err.message || 'Favori işlemi başarısız.', 'error');
    }
  }

  // Dolabımda Ne Var?
  function renderFridgeChips() {
    var container = document.getElementById('fridge-chips-container');
    var countBadge = document.getElementById('fridge-selected-count');
    if (!container) {
      return;
    }

    if (countBadge) {
      countBadge.textContent = state.selectedFridgeIds.size + ' malzeme seçildi';
    }

    var query = state.fridgeSearch.trim().toLocaleLowerCase('tr-TR');
    var filtered = state.ingredients.filter(function (ing) {
      if (!query) return true;
      return String(ing.name || '').toLocaleLowerCase('tr-TR').indexOf(query) !== -1;
    });

    if (filtered.length === 0) {
      container.innerHTML = '<p class="muted-note">Aramanızla eşleşen malzeme bulunamadı.</p>';
      return;
    }

    container.innerHTML = filtered
      .map(function (ing) {
        var selected = state.selectedFridgeIds.has(Number(ing.id));
        return (
          '<button type="button" class="chip-btn ' +
          (selected ? 'selected' : '') +
          '" data-fridge-ing-id="' +
          escapeHtml(ing.id) +
          '">' +
          (selected ? '✓ ' : '+ ') +
          escapeHtml(ing.name) +
          '</button>'
        );
      })
      .join('');
  }

  async function runFridgeMatch() {
    var resultsEl = document.getElementById('fridge-results-container');
    var ids = Array.from(state.selectedFridgeIds);
    if (ids.length === 0) {
      showToast('Lütfen dolabınızdan en az bir malzeme seçin.', 'error');
      return;
    }

    try {
      resultsEl.innerHTML = '<div class="empty-state"><p>Uygun tarifler hesaplanıyor...</p></div>';
      var matches = await global.ApiService.matchRecipes(ids);
      var list = Array.isArray(matches) ? matches : [];

      if (list.length === 0) {
        resultsEl.innerHTML =
          '<div class="empty-state"><p>Seçtiğiniz malzemelerle eşleşen bir tarif bulunamadı. Daha fazla malzeme seçmeyi deneyin.</p></div>';
        return;
      }

      resultsEl.innerHTML = list
        .map(function (item) {
          var recipe = item.recipe || {};
          var matched = Array.isArray(item.matchedIngredients) ? item.matchedIngredients : [];
          var missing = Array.isArray(item.missingIngredients) ? item.missingIngredients : [];
          var missingIds = missing.map(function (m) {
            return m.ingredientId;
          });

          return (
            '<article class="match-card">' +
            '<div class="match-card-media">' +
            renderVisualMarkup(recipe.imageUrl, recipe.title, true) +
            '<span class="match-percent-badge match-percent-overlay">%' +
            escapeHtml(item.matchPercentage) +
            ' Eşleşme (' +
            escapeHtml(item.matchedCount) +
            '/' +
            escapeHtml(item.totalIngredientsCount) +
            ')</span>' +
            '</div>' +
            '<div class="match-card-body">' +
            '<div class="match-header">' +
            '<div>' +
            '<h3>' +
            escapeHtml(recipe.title) +
            '</h3>' +
            '<span class="badge-soft">' +
            escapeHtml(recipe.categoryName || '') +
            ' • ' +
            escapeHtml(recipe.caloriesPerServing || 0) +
            ' kcal/porsiyon</span>' +
            '</div>' +
            '</div>' +
            '<div class="match-lists">' +
            '<div>' +
            '<small><strong>Elinizde Olanlar:</strong></small>' +
            '<div class="match-pill-group">' +
            (matched.length
              ? matched
                  .map(function (m) {
                    return '<span class="ing-pill-have">✓ ' + escapeHtml(m.ingredientName) + '</span>';
                  })
                  .join('')
              : '<span class="muted-note">Yok</span>') +
            '</div>' +
            '</div>' +
            '<div>' +
            '<small><strong>Eksik Malzemeler:</strong></small>' +
            '<div class="match-pill-group">' +
            (missing.length
              ? missing
                  .map(function (m) {
                    return (
                      '<span class="ing-pill-miss">' +
                      escapeHtml(m.ingredientName) +
                      ' (' +
                      escapeHtml(formatQuantity(m.quantity)) +
                      ' ' +
                      escapeHtml(m.unit) +
                      ')</span>'
                    );
                  })
                  .join('')
              : '<span class="ing-pill-have">Tüm malzemeler hazır!</span>') +
            '</div>' +
            '</div>' +
            '</div>' +
            '<div class="match-footer">' +
            '<button type="button" class="btn btn-primary btn-sm" data-open-recipe="' +
            escapeHtml(recipe.id) +
            '">Tarifi Aç</button>' +
            (missingIds.length > 0
              ? '<button type="button" class="btn btn-soft btn-sm" data-add-missing-recipe="' +
                escapeHtml(recipe.id) +
                '" data-missing-ids="' +
                escapeHtml(missingIds.join(',')) +
                '">Eksikleri Not Defterine Ekle</button>'
              : '') +
            '</div>' +
            '</div>' +
            '</article>'
          );
        })
        .join('');
    } catch (err) {
      showToast(err.message || 'Tarif eşleştirme başarısız oldu.', 'error');
    }
  }

  async function addMissingIngredientsToNotebook(recipeId, ingredientIds) {
    if (!state.currentUser) {
      showToast('Not defterine eklemek için lütfen giriş yapın.', 'error');
      openAuthModal('login');
      return;
    }

    try {
      var added = await global.ApiService.addMissingFromRecipe(Number(recipeId), ingredientIds);
      var count = Array.isArray(added) ? added.length : 0;
      if (count > 0) {
        showToast(count + ' eksik malzeme alışveriş not defterinize eklendi.', 'success');
      } else {
        showToast('Bu malzemeler alışveriş listenizde zaten mevcut.', 'success');
      }
      if (state.activeSection === 'notebook') {
        await loadNotebook();
      }
    } catch (err) {
      showToast(err.message || 'Malzemeler not defterine eklenemedi.', 'error');
    }
  }

  // Alışveriş Not Defteri
  async function loadNotebook() {
    syncAuthGates();
    if (!state.currentUser) {
      return;
    }

    try {
      var items = await global.ApiService.getNotebook();
      var list = Array.isArray(items) ? items : [];
      var listEl = document.getElementById('notebook-list');
      var emptyEl = document.getElementById('notebook-empty');
      var badgeEl = document.getElementById('notebook-summary-badge');

      var remaining = list.filter(function (x) {
        return !x.isPurchased;
      }).length;
      if (badgeEl) {
        badgeEl.textContent = list.length + ' öğe (' + remaining + ' alınacak)';
      }

      emptyEl.classList.toggle('hidden', list.length > 0);
      listEl.innerHTML = list
        .map(function (item) {
          return (
            '<li class="notebook-item ' +
            (item.isPurchased ? 'purchased' : '') +
            '">' +
            '<div class="notebook-item-left">' +
            '<input type="checkbox" class="notebook-check" data-toggle-notebook="' +
            escapeHtml(item.id) +
            '" ' +
            (item.isPurchased ? 'checked' : '') +
            ' aria-label="' +
            escapeHtml(item.itemName) +
            ' alındı olarak işaretle" />' +
            '<div class="notebook-item-text">' +
            '<span class="notebook-item-title">' +
            escapeHtml(item.itemName) +
            ' — ' +
            escapeHtml(formatQuantity(item.quantity)) +
            ' ' +
            escapeHtml(item.unit) +
            '</span>' +
            (item.recipeTitle
              ? '<span class="notebook-item-meta">Tarif: ' + escapeHtml(item.recipeTitle) + '</span>'
              : '') +
            '</div>' +
            '</div>' +
            '<button type="button" class="btn btn-danger btn-sm" data-delete-notebook="' +
            escapeHtml(item.id) +
            '">Sil</button>' +
            '</li>'
          );
        })
        .join('');
    } catch (err) {
      showToast(err.message || 'Not defteri yüklenemedi.', 'error');
    }
  }

  // Günlük Kalori Takipçisi
  function populateCalorieRecipeSelect() {
    var sel = document.getElementById('calorie-recipe-select');
    if (!sel) {
      return;
    }
    var currentVal = sel.value;
    var html = '<option value="">-- Özel Yiyecek Gir --</option>';
    state.allRecipesList.forEach(function (r) {
      html +=
        '<option value="' +
        escapeHtml(r.id) +
        '" data-title="' +
        escapeHtml(r.title) +
        '" data-kcal="' +
        escapeHtml(r.caloriesPerServing) +
        '">' +
        escapeHtml(r.title) +
        ' (' +
        escapeHtml(r.caloriesPerServing) +
        ' kcal)</option>';
    });
    sel.innerHTML = html;
    if (currentVal) {
      sel.value = currentVal;
    }
  }

  async function loadCalories() {
    syncAuthGates();
    if (!state.currentUser) {
      return;
    }

    var dateInput = document.getElementById('calorie-date-input');
    if (dateInput && !dateInput.value) {
      dateInput.value = getLocalTodayDate();
    }
    var selectedDate = dateInput ? dateInput.value : getLocalTodayDate();

    try {
      var summary = await global.ApiService.getCalories(selectedDate);
      var entries = summary && Array.isArray(summary.entries) ? summary.entries : [];
      var totalCalories = summary && typeof summary.totalCalories === 'number' ? summary.totalCalories : 0;

      document.getElementById('calorie-daily-total').textContent = totalCalories + ' kcal';
      document.getElementById('calorie-entry-count').textContent = entries.length + ' kayıt';

      var listEl = document.getElementById('calorie-entries-list');
      var emptyEl = document.getElementById('calorie-empty');
      emptyEl.classList.toggle('hidden', entries.length > 0);

      listEl.innerHTML = entries
        .map(function (entry) {
          return (
            '<li class="calorie-entry-item">' +
            '<div>' +
            '<strong>' +
            escapeHtml(entry.foodName) +
            '</strong> ' +
            '<span class="muted-note">(' +
            escapeHtml(formatQuantity(entry.servings)) +
            ' porsiyon × ' +
            escapeHtml(entry.caloriesPerServing) +
            ' kcal)</span>' +
            '</div>' +
            '<div class="table-actions">' +
            '<span class="badge-soft">' +
            escapeHtml(entry.totalCalories) +
            ' kcal</span>' +
            '<button type="button" class="btn btn-danger btn-sm" data-delete-calorie="' +
            escapeHtml(entry.id) +
            '">Sil</button>' +
            '</div>' +
            '</li>'
          );
        })
        .join('');
    } catch (err) {
      showToast(err.message || 'Kalori kayıtları yüklenemedi.', 'error');
    }
  }

  async function logRecipeEatenToday(recipe, servings) {
    if (!state.currentUser) {
      showToast('Kalori takibine eklemek için lütfen giriş yapın.', 'error');
      openAuthModal('login');
      return;
    }

    try {
      await global.ApiService.addCalorieEntry({
        recipeId: Number(recipe.id),
        foodName: recipe.title,
        servings: Number(servings) || 1,
        caloriesPerServing: Number(recipe.caloriesPerServing) || 0,
        loggedDate: getLocalTodayDate()
      });
      showToast('"' + recipe.title + '" bugünkü kalori kaydınıza eklendi.', 'success');
      if (state.activeSection === 'calories') {
        await loadCalories();
      }
    } catch (err) {
      showToast(err.message || 'Kalori kaydı eklenemedi.', 'error');
    }
  }

  // Favorilerim
  async function loadFavorites() {
    syncAuthGates();
    if (!state.currentUser) {
      return;
    }

    try {
      var list = await global.ApiService.getFavorites();
      var recipes = Array.isArray(list) ? list : [];
      var emptyEl = document.getElementById('favorites-empty');
      emptyEl.classList.toggle('hidden', recipes.length > 0);
      renderRecipeGrid('favorites-grid', recipes);
    } catch (err) {
      showToast(err.message || 'Favoriler yüklenemedi.', 'error');
    }
  }

  async function refreshRecipeDetailKeepingStep(recipeId) {
    try {
      var detail = await global.ApiService.getRecipeById(recipeId);
      state.currentDetailRecipe = detail;
      renderRecipeDetailModal();
    } catch (err) {
      showToast(err.message || 'Tarif detayı yenilenemedi.', 'error');
    }
  }

  function setCompletionRating(rating) {
    var val = Math.max(1, Math.min(5, Number(rating) || 5));
    state.completionRating = val;
    var input = document.getElementById('completion-rating-value');
    if (input) input.value = String(val);

    var labels = {
      1: '1 / 5 — Geliştirilmeli',
      2: '2 / 5 — Orta',
      3: '3 / 5 — İyi',
      4: '4 / 5 — Çok İyi',
      5: '5 / 5 — Harika!'
    };
    var labelEl = document.getElementById('completion-rating-label');
    if (labelEl) labelEl.textContent = labels[val] || '5 / 5 — Harika!';

    document.querySelectorAll('#completion-star-picker .star-btn').forEach(function (btn) {
      var starVal = Number(btn.getAttribute('data-star-value'));
      btn.classList.toggle('active', starVal <= val);
      btn.setAttribute('aria-pressed', starVal === val ? 'true' : 'false');
    });
  }

  function openCompletionReviewModal() {
    var recipe = state.currentDetailRecipe;
    if (!recipe) return;

    var titleEl = document.getElementById('completion-recipe-title');
    if (titleEl) {
      titleEl.textContent = '"' + recipe.title + '" tarifini tamamladınız!';
    }

    var formEl = document.getElementById('completion-review-form');
    var authPrompt = document.getElementById('completion-auth-prompt');
    var errEl = document.getElementById('completion-review-error');
    if (errEl) errEl.classList.add('hidden');

    var canReview = Boolean(state.currentUser) && recipe.isApproved !== false;
    if (formEl && authPrompt) {
      if (recipe.isApproved === false) {
        formEl.classList.add('hidden');
        authPrompt.querySelector('p').textContent = 'Bu tarif henüz onay sürecinde olduğu için puan ve yorum kaydı kapalıdır.';
        var loginBtn = document.getElementById('completion-open-login-btn');
        if (loginBtn) loginBtn.classList.add('hidden');
        authPrompt.classList.remove('hidden');
      } else if (canReview) {
        setCompletionRating(5);
        var commentInput = document.getElementById('completion-comment');
        if (commentInput) commentInput.value = '';
        formEl.classList.remove('hidden');
        authPrompt.classList.add('hidden');
      } else {
        authPrompt.querySelector('p').textContent = 'Yorum bırakmak ve puan vermek için giriş yapın.';
        var loginBtn2 = document.getElementById('completion-open-login-btn');
        if (loginBtn2) loginBtn2.classList.remove('hidden');
        formEl.classList.add('hidden');
        authPrompt.classList.remove('hidden');
      }
    }

    openModal('completion-review-modal');
  }

  // Admin Paneli
  function populateAdminCategorySelect() {
    var optionsHtml = state.categories
      .map(function (c) {
        return '<option value="' + escapeHtml(c.id) + '">' + escapeHtml(c.name) + '</option>';
      })
      .join('');

    ['admin-recipe-category', 'user-recipe-category'].forEach(function (selectId) {
      var sel = document.getElementById(selectId);
      if (!sel) return;
      var prev = sel.value;
      sel.innerHTML = optionsHtml;
      if (prev) sel.value = prev;
    });
  }

  function findIngredientByName(name) {
    var target = String(name || '').trim().toLocaleLowerCase('tr-TR');
    if (!target) return null;
    return state.ingredients.find(function (ing) {
      return String(ing.name || '').trim().toLocaleLowerCase('tr-TR') === target;
    }) || null;
  }

  function createIngredientRowElement(rowData) {
    var data = rowData || { ingredientId: '', ingredientName: '', quantity: 100, unit: 'gram', notes: '' };
    var row = document.createElement('div');
    row.className = 'ingredient-row-item';

    var initialName = data.ingredientName || '';
    if (!initialName && data.ingredientId) {
      var found = state.ingredients.find(function (ing) { return Number(ing.id) === Number(data.ingredientId); });
      if (found) initialName = found.name;
    }

    row.innerHTML =
      '<input type="text" list="ingredients-datalist" class="form-control admin-ing-name" maxlength="100" value="' +
      escapeHtml(initialName) +
      '" placeholder="Malzeme yazın veya seçin..." required autocomplete="off" />' +
      '<input type="number" class="form-control admin-ing-qty" min="0.01" step="0.1" value="' +
      escapeHtml(data.quantity || 1) +
      '" placeholder="Miktar" required />' +
      '<input type="text" class="form-control admin-ing-unit" maxlength="30" value="' +
      escapeHtml(data.unit || 'gram') +
      '" placeholder="Birim" required />' +
      '<input type="text" class="form-control admin-ing-notes" maxlength="120" value="' +
      escapeHtml(data.notes || '') +
      '" placeholder="Not (isteğe bağlı)" />' +
      '<button type="button" class="btn btn-danger btn-sm admin-remove-ing-row">Çıkar</button>';

    var nameEl = row.querySelector('.admin-ing-name');
    var unitEl = row.querySelector('.admin-ing-unit');
    if (nameEl && unitEl) {
      nameEl.addEventListener('change', function () {
        var matched = findIngredientByName(nameEl.value);
        if (matched && matched.defaultUnit) {
          unitEl.value = matched.defaultUnit;
        }
      });
    }

    return row;
  }

  function addAdminIngredientRow(rowData) {
    var container = document.getElementById('admin-recipe-ingredients-rows');
    if (!container) return;
    container.appendChild(createIngredientRowElement(rowData));
  }

  function addUserIngredientRow(rowData) {
    var container = document.getElementById('user-recipe-ingredients-rows');
    if (!container) return;
    container.appendChild(createIngredientRowElement(rowData));
  }

  function collectIngredientRowsPayload(containerSelector) {
    var ingredientRows = Array.from(document.querySelectorAll(containerSelector + ' .ingredient-row-item'));
    var ingredients = [];
    var seenKeys = new Set();

    for (var i = 0; i < ingredientRows.length; i += 1) {
      var row = ingredientRows[i];
      var rawName = row.querySelector('.admin-ing-name').value.trim().replace(/\s+/g, ' ');
      var qty = Number(row.querySelector('.admin-ing-qty').value);
      var unit = row.querySelector('.admin-ing-unit').value.trim();
      var notes = row.querySelector('.admin-ing-notes').value.trim() || null;

      if (rawName.length < 2 || !Number.isFinite(qty) || qty <= 0 || !unit) {
        showToast('Tüm malzeme satırlarında en az 2 karakterli malzeme adı, miktar (>0) ve birim girilmelidir.', 'error');
        return null;
      }

      var key = rawName.toLocaleLowerCase('tr-TR');
      if (seenKeys.has(key)) {
        showToast('Aynı malzeme bir tarifte birden fazla kez eklenemez.', 'error');
        return null;
      }
      seenKeys.add(key);

      var matched = findIngredientByName(rawName);
      if (matched) {
        ingredients.push({ ingredientId: matched.id, quantity: qty, unit: unit, notes: notes });
      } else {
        ingredients.push({ ingredientName: rawName, quantity: qty, unit: unit, notes: notes });
      }
    }

    if (ingredients.length === 0) {
      showToast('Tarif için en az bir malzeme eklemelisiniz.', 'error');
      return null;
    }

    return ingredients;
  }

  function updateImagePreview(prefix, url) {
    var previewBox = document.getElementById(prefix + '-recipe-image-preview');
    var previewImg = document.getElementById(prefix + '-recipe-image-preview-img');
    var clearBtn = document.getElementById(prefix + '-recipe-image-clear');
    if (!previewBox || !previewImg) return;

    if (isSafeImageUrl(url)) {
      var trimmed = url.trim();
      var src = /^https?:\/\//i.test(trimmed) ? trimmed : (trimmed.charAt(0) === '/' ? trimmed.slice(1) : trimmed);
      previewImg.onerror = function () {
        previewBox.classList.add('hidden');
      };
      previewImg.src = src;
      previewBox.classList.remove('hidden');
      if (clearBtn) clearBtn.classList.remove('hidden');
    } else {
      previewImg.removeAttribute('src');
      previewBox.classList.add('hidden');
      if (clearBtn) clearBtn.classList.add('hidden');
    }
  }

  function resetImagePicker(prefix) {
    var urlInput = document.getElementById(prefix + '-recipe-image');
    var fileInput = document.getElementById(prefix + '-recipe-image-file');
    var statusEl = document.getElementById(prefix + '-recipe-image-status');
    if (urlInput) urlInput.value = '';
    if (fileInput) fileInput.value = '';
    if (statusEl) {
      statusEl.textContent = '';
      statusEl.className = 'image-upload-status hidden';
    }
    updateImagePreview(prefix, '');
  }

  function bindImagePicker(prefix) {
    var urlInput = document.getElementById(prefix + '-recipe-image');
    var fileInput = document.getElementById(prefix + '-recipe-image-file');
    var clearBtn = document.getElementById(prefix + '-recipe-image-clear');
    var statusEl = document.getElementById(prefix + '-recipe-image-status');

    if (urlInput) {
      urlInput.addEventListener('input', function () {
        if (statusEl) {
          statusEl.textContent = '';
          statusEl.className = 'image-upload-status hidden';
        }
        updateImagePreview(prefix, urlInput.value);
      });
    }

    if (clearBtn) {
      clearBtn.addEventListener('click', function () {
        resetImagePicker(prefix);
      });
    }

    if (fileInput) {
      fileInput.addEventListener('change', async function () {
        var file = fileInput.files && fileInput.files[0];
        if (!file) return;

        if (!state.currentUser) {
          fileInput.value = '';
          showToast('Görsel yüklemek için lütfen giriş yapın.', 'error');
          openAuthModal('login');
          return;
        }

        var allowedTypes = ['image/jpeg', 'image/png', 'image/webp'];
        var lowerName = String(file.name || '').toLowerCase();
        var validExt = /\.(jpe?g|png|webp)$/.test(lowerName);
        if (!validExt || (file.type && allowedTypes.indexOf(file.type.toLowerCase()) === -1)) {
          fileInput.value = '';
          if (statusEl) {
            statusEl.textContent = 'Yalnızca JPG, PNG veya WEBP dosyası seçebilirsiniz.';
            statusEl.className = 'image-upload-status is-error';
          }
          showToast('Yalnızca JPG, PNG veya WEBP görselleri desteklenir.', 'error');
          return;
        }

        if (file.size > 5 * 1024 * 1024) {
          fileInput.value = '';
          if (statusEl) {
            statusEl.textContent = 'Dosya boyutu en fazla 5 MB olabilir.';
            statusEl.className = 'image-upload-status is-error';
          }
          showToast('Görsel boyutu en fazla 5 MB olabilir.', 'error');
          return;
        }

        if (statusEl) {
          statusEl.textContent = 'Görsel yükleniyor...';
          statusEl.className = 'image-upload-status';
        }

        try {
          var uploaded = await global.ApiService.uploadImage(file);
          if (urlInput) urlInput.value = uploaded.url;
          updateImagePreview(prefix, uploaded.url);
          if (statusEl) {
            statusEl.textContent = 'Yüklendi ✓ (' + file.name + ')';
            statusEl.className = 'image-upload-status is-success';
          }
          showToast('Görsel başarıyla yüklendi.', 'success');
        } catch (err) {
          fileInput.value = '';
          if (statusEl) {
            statusEl.textContent = err.message || 'Görsel yüklenemedi.';
            statusEl.className = 'image-upload-status is-error';
          }
          showToast(err.message || 'Görsel yüklenemedi.', 'error');
        }
      });
    }
  }

  function resetUserRecipeForm() {
    var form = document.getElementById('user-recipe-form');
    if (!form) return;
    document.getElementById('user-recipe-id').value = '';
    document.getElementById('user-recipe-form-title').textContent = 'Tarif Öner / Kendi Tarifini Ekle';
    document.getElementById('user-recipe-submit-btn').textContent = 'Onaya Gönder';
    document.getElementById('user-recipe-cancel-edit').classList.add('hidden');
    form.reset();
    resetImagePicker('user');
    document.getElementById('user-recipe-prep').value = '15';
    document.getElementById('user-recipe-cook').value = '25';
    document.getElementById('user-recipe-servings').value = '4';
    document.getElementById('user-recipe-calories').value = '240';
    var rows = document.getElementById('user-recipe-ingredients-rows');
    if (rows) {
      rows.innerHTML = '';
      addUserIngredientRow();
    }
  }

  function getStatusBadgeClass(status) {
    if (status === 'Approved') return 'is-approved';
    if (status === 'Rejected') return 'is-rejected';
    return 'is-pending';
  }

  function parseUtcDate(value) {
    if (!value) return null;
    var raw = String(value).trim();
    if (!raw) return null;
    var hasTz = /Z$/i.test(raw) || /[+-]\d{2}:\d{2}$/.test(raw);
    var parsed = Date.parse(hasTz ? raw : raw + 'Z');
    return Number.isFinite(parsed) ? parsed : null;
  }

  function stopMyRecipesPolling() {
    if (myRecipesPollTimer !== null) {
      global.clearInterval(myRecipesPollTimer);
      myRecipesPollTimer = null;
    }
  }

  function ensureMyRecipesPolling(hasPending) {
    if (!hasPending || state.activeSection !== 'my-recipes' || !state.currentUser) {
      stopMyRecipesPolling();
      return;
    }
    if (myRecipesPollTimer === null) {
      myRecipesPollTimer = global.setInterval(function () {
        if (state.activeSection === 'my-recipes' && state.currentUser) {
          loadMyRecipes(true);
        } else {
          stopMyRecipesPolling();
        }
      }, 8000);
    }
  }

  async function loadMyRecipes(isPoll) {
    syncAuthGates();
    if (!state.currentUser) {
      stopMyRecipesPolling();
      return;
    }

    if (!isPoll) {
      populateAdminCategorySelect();
      var userRows = document.getElementById('user-recipe-ingredients-rows');
      if (userRows && userRows.children.length === 0) {
        addUserIngredientRow();
      }
    }

    try {
      var list = await global.ApiService.getMyRecipes();
      var recipes = Array.isArray(list) ? list : [];
      var newlyPublished = false;

      if (isPoll) {
        recipes.forEach(function (r) {
          var prev = previousMyRecipeStatuses[r.id];
          if (prev === 'Pending' && r.approvalStatus === 'Approved') {
            newlyPublished = true;
            showToast('"' + r.title + '" onaylandı ve katalogda yayınlandı!', 'success');
          } else if (prev === 'Pending' && r.approvalStatus === 'Rejected') {
            showToast('"' + r.title + '" otomatik incelemede reddedildi.', 'error');
          }
        });
      }

      previousMyRecipeStatuses = {};
      recipes.forEach(function (r) {
        previousMyRecipeStatuses[r.id] = r.approvalStatus;
      });

      state.myRecipes = recipes;

      var badgeEl = document.getElementById('my-recipes-summary-badge');
      var listEl = document.getElementById('my-recipes-list');
      var emptyEl = document.getElementById('my-recipes-empty');

      var hasPending = recipes.some(function (r) { return r.approvalStatus === 'Pending'; });

      if (badgeEl) {
        badgeEl.textContent = recipes.length + ' tarif';
      }
      emptyEl.classList.toggle('hidden', recipes.length > 0);

      listEl.innerHTML = recipes
        .map(function (r) {
          var badgeClass = getStatusBadgeClass(r.approvalStatus);
          var statusText = r.approvalStatusLabel || (r.approvalStatus === 'Approved' ? 'Onaylandı' : r.approvalStatus === 'Rejected' ? 'Reddedildi' : 'Beklemede');
          var createdMs = parseUtcDate(r.createdAtUtc);
          var dateText = createdMs ? new Date(createdMs).toLocaleDateString('tr-TR') : '';
          var noteText = r.reviewNote || '';

          if (r.approvalStatus === 'Pending' && createdMs !== null) {
            var remainingSec = Math.max(0, 60 - Math.floor((Date.now() - createdMs) / 1000));
            noteText = remainingSec > 0
              ? 'Otomatik inceleme bekliyor (~' + remainingSec + ' sn kaldı).'
              : 'Otomatik inceleme çalışıyor, sonuç birazdan güncellenecek...';
          }

          return (
            '<article class="my-recipe-card">' +
            '<div class="my-recipe-thumb">' +
            renderVisualMarkup(r.imageUrl, r.title) +
            '</div>' +
            '<div class="my-recipe-body">' +
            '<div class="my-recipe-top">' +
            '<h4>' + escapeHtml(r.title) + '</h4>' +
            '<span class="status-badge ' + badgeClass + '">' + escapeHtml(statusText) + '</span>' +
            '</div>' +
            '<div class="my-recipe-meta">' +
            escapeHtml(r.categoryName || '') + ' • ' + escapeHtml(r.caloriesPerServing) + ' kcal • ' + escapeHtml(dateText) +
            '</div>' +
            (noteText
              ? '<p class="recipe-review-note ' + badgeClass + '">' + escapeHtml(noteText) + '</p>'
              : '') +
            '<div class="my-recipe-actions">' +
            '<button type="button" class="btn btn-soft btn-sm" data-open-recipe="' + escapeHtml(r.id) + '">İncele</button>' +
            '<button type="button" class="btn btn-outline btn-sm" data-edit-my-recipe="' + escapeHtml(r.id) + '">Düzenle</button>' +
            '</div>' +
            '</div>' +
            '</article>'
          );
        })
        .join('');

      ensureMyRecipesPolling(hasPending);
      if (newlyPublished) {
        await loadRecipesCatalog();
      }
    } catch (err) {
      if (!isPoll) {
        showToast(err.message || 'Tarifleriniz yüklenemedi.', 'error');
      }
    }
  }

  function resetAdminRecipeForm() {
    document.getElementById('admin-recipe-id').value = '';
    document.getElementById('admin-recipe-form-title').textContent = 'Yeni Tarif Ekle';
    document.getElementById('admin-recipe-cancel-edit').classList.add('hidden');
    document.getElementById('admin-recipe-form').reset();
    resetImagePicker('admin');
    document.getElementById('admin-recipe-prep').value = '15';
    document.getElementById('admin-recipe-cook').value = '30';
    document.getElementById('admin-recipe-servings').value = '4';
    document.getElementById('admin-recipe-calories').value = '250';
    var rows = document.getElementById('admin-recipe-ingredients-rows');
    rows.innerHTML = '';
    addAdminIngredientRow();
  }

  function resetAdminCategoryForm() {
    document.getElementById('admin-category-id').value = '';
    document.getElementById('admin-category-form-title').textContent = 'Yeni Kategori Ekle';
    document.getElementById('admin-category-cancel-edit').classList.add('hidden');
    document.getElementById('admin-category-form').reset();
  }

  function resetAdminIngredientForm() {
    document.getElementById('admin-ingredient-id').value = '';
    document.getElementById('admin-ingredient-form-title').textContent = 'Yeni Malzeme Ekle';
    document.getElementById('admin-ingredient-cancel-edit').classList.add('hidden');
    document.getElementById('admin-ingredient-form').reset();
    document.getElementById('admin-ingredient-unit').value = 'gram';
    document.getElementById('admin-ingredient-kcal').value = '100';
  }

  async function loadAdminData() {
    if (!isAdmin()) {
      return;
    }

    await Promise.all([loadCategories(), loadIngredients(), loadAllRecipesForSelect(), refreshPendingCountBadge()]);

    // Onay Bekleyen Tarifler listesi
    var pendingListEl = document.getElementById('admin-pending-list');
    var pendingEmptyEl = document.getElementById('admin-pending-empty');
    if (pendingListEl && pendingEmptyEl) {
      var pending = state.pendingRecipes || [];
      pendingEmptyEl.classList.toggle('hidden', pending.length > 0);
      pendingListEl.innerHTML = pending
        .map(function (r) {
          var totalMins = (Number(r.prepTimeMinutes) || 0) + (Number(r.cookTimeMinutes) || 0);
          var author = r.createdByUserName || 'Kullanıcı';
          var dateText = r.createdAtUtc ? new Date(r.createdAtUtc).toLocaleDateString('tr-TR') : '';
          return (
            '<article class="pending-card">' +
            '<div class="pending-thumb">' + renderVisualMarkup(r.imageUrl, r.title) + '</div>' +
            '<div class="pending-content">' +
            '<div class="pending-head">' +
            '<h4>' + escapeHtml(r.title) + '</h4>' +
            '<span class="status-badge is-pending">Beklemede</span>' +
            '</div>' +
            '<p class="pending-desc">' + escapeHtml(r.description) + '</p>' +
            '<div class="pending-meta">' +
            '<span class="meta-pill">Gönderen: ' + escapeHtml(author) + '</span>' +
            '<span class="meta-pill">' + escapeHtml(r.categoryName || '') + '</span>' +
            '<span class="meta-pill">' + escapeHtml(r.caloriesPerServing) + ' kcal</span>' +
            '<span class="meta-pill">' + escapeHtml(totalMins) + ' dk</span>' +
            (dateText ? '<span class="meta-pill">' + escapeHtml(dateText) + '</span>' : '') +
            '</div>' +
            '<div class="pending-actions">' +
            '<button type="button" class="btn btn-outline btn-sm" data-open-recipe="' + escapeHtml(r.id) + '">İncele</button>' +
            '<button type="button" class="btn btn-success-soft btn-sm" data-admin-approve-recipe="' + escapeHtml(r.id) + '">✓ Onayla</button>' +
            '<button type="button" class="btn btn-soft btn-sm" data-admin-reject-recipe="' + escapeHtml(r.id) + '">Reddet</button>' +
            '<button type="button" class="btn btn-danger btn-sm" data-admin-del-recipe="' + escapeHtml(r.id) + '">Sil</button>' +
            '</div>' +
            '</div>' +
            '</article>'
          );
        })
        .join('');
    }

    // Tarif tablosu
    var recipesTbody = document.getElementById('admin-recipes-tbody');
    recipesTbody.innerHTML = state.allRecipesList
      .map(function (r) {
        return (
          '<tr>' +
          '<td><strong>' +
          escapeHtml(r.title) +
          '</strong></td>' +
          '<td>' +
          escapeHtml(r.categoryName || '') +
          '</td>' +
          '<td>' +
          escapeHtml(r.servings) +
          '</td>' +
          '<td>' +
          escapeHtml(r.caloriesPerServing) +
          ' kcal</td>' +
          '<td class="table-actions">' +
          '<button type="button" class="btn btn-soft btn-sm" data-admin-edit-recipe="' +
          escapeHtml(r.id) +
          '">Düzenle</button>' +
          '<button type="button" class="btn btn-danger btn-sm" data-admin-del-recipe="' +
          escapeHtml(r.id) +
          '">Sil</button>' +
          '</td>' +
          '</tr>'
        );
      })
      .join('');

    // Kategori tablosu
    var catTbody = document.getElementById('admin-categories-tbody');
    catTbody.innerHTML = state.categories
      .map(function (c) {
        return (
          '<tr>' +
          '<td><strong>' +
          escapeHtml(c.name) +
          '</strong></td>' +
          '<td>' +
          escapeHtml(c.slug) +
          '</td>' +
          '<td>' +
          escapeHtml(c.recipeCount || 0) +
          '</td>' +
          '<td class="table-actions">' +
          '<button type="button" class="btn btn-soft btn-sm" data-admin-edit-cat="' +
          escapeHtml(c.id) +
          '">Düzenle</button>' +
          '<button type="button" class="btn btn-danger btn-sm" data-admin-del-cat="' +
          escapeHtml(c.id) +
          '">Sil</button>' +
          '</td>' +
          '</tr>'
        );
      })
      .join('');

    // Malzeme tablosu
    var ingTbody = document.getElementById('admin-ingredients-tbody');
    ingTbody.innerHTML = state.ingredients
      .map(function (i) {
        return (
          '<tr>' +
          '<td><strong>' +
          escapeHtml(i.name) +
          '</strong></td>' +
          '<td>' +
          escapeHtml(i.defaultUnit) +
          '</td>' +
          '<td>' +
          escapeHtml(i.caloriesPer100g) +
          ' kcal</td>' +
          '<td class="table-actions">' +
          '<button type="button" class="btn btn-soft btn-sm" data-admin-edit-ing="' +
          escapeHtml(i.id) +
          '">Düzenle</button>' +
          '<button type="button" class="btn btn-danger btn-sm" data-admin-del-ing="' +
          escapeHtml(i.id) +
          '">Sil</button>' +
          '</td>' +
          '</tr>'
        );
      })
      .join('');

    if (document.getElementById('admin-recipe-ingredients-rows').children.length === 0) {
      addAdminIngredientRow();
    }
  }

  // Olay Bağlayıcıları
  function bindEvents() {
    // Mobil menü aç/kapat
    var mobileMenuBtn = document.getElementById('mobile-menu-toggle');
    var mainNav = document.getElementById('main-nav');
    if (mobileMenuBtn && mainNav) {
      mobileMenuBtn.addEventListener('click', function () {
        var expanded = mainNav.classList.toggle('open');
        mobileMenuBtn.setAttribute('aria-expanded', expanded ? 'true' : 'false');
      });
    }

    // Ana gezinme
    document.querySelectorAll('.main-nav .nav-link').forEach(function (btn) {
      btn.addEventListener('click', function () {
        navigateToSection(btn.getAttribute('data-section'));
      });
    });

    document.getElementById('brand-home').addEventListener('click', function (e) {
      e.preventDefault();
      navigateToSection('catalog');
    });

    document.querySelectorAll('[data-jump]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        navigateToSection(btn.getAttribute('data-jump'));
      });
    });

    // Auth modal & butonlar
    document.getElementById('open-login-btn').addEventListener('click', function () {
      openAuthModal('login');
    });
    document.getElementById('open-register-btn').addEventListener('click', function () {
      openAuthModal('register');
    });
    document.getElementById('tab-login-btn').addEventListener('click', function () {
      switchAuthTab('login');
    });
    document.getElementById('tab-register-btn').addEventListener('click', function () {
      switchAuthTab('register');
    });

    document.querySelectorAll('[data-open-auth]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        openAuthModal(btn.getAttribute('data-open-auth'));
      });
    });

    document.querySelectorAll('[data-close-modal]').forEach(function (el) {
      el.addEventListener('click', function () {
        closeModal(el.getAttribute('data-close-modal'));
      });
    });

    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape') {
        document.querySelectorAll('.modal:not(.hidden)').forEach(function (m) {
          closeModal(m.id);
        });
      }
    });

    // Giriş formu
    document.getElementById('login-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      var errEl = document.getElementById('login-error');
      var email = document.getElementById('login-email').value.trim();
      var password = document.getElementById('login-password').value;

      if (!email || email.indexOf('@') === -1 || password.length < 6) {
        errEl.textContent = 'Lütfen geçerli bir e-posta adresi ve en az 6 karakterli şifre girin.';
        errEl.classList.remove('hidden');
        return;
      }

      try {
        errEl.classList.add('hidden');
        var res = await global.ApiService.login({ email: email, password: password });
        state.currentUser = res.user;
        updateAuthUI();
        closeModal('auth-modal');
        document.getElementById('login-form').reset();
        showToast('Hoş geldiniz, ' + (res.user.fullName || 'Kullanıcı') + '!', 'success');
        await loadRecipesCatalog();
        if (state.activeSection === 'notebook') await loadNotebook();
        if (state.activeSection === 'calories') await loadCalories();
        if (state.activeSection === 'favorites') await loadFavorites();
        if (state.activeSection === 'my-recipes') await loadMyRecipes();
        if (state.activeSection === 'admin' && isAdmin()) await loadAdminData();
      } catch (err) {
        errEl.textContent = err.message || 'Giriş başarısız.';
        errEl.classList.remove('hidden');
      }
    });

    // Kayıt formu
    document.getElementById('register-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      var errEl = document.getElementById('register-error');
      var fullName = document.getElementById('register-fullname').value.trim();
      var email = document.getElementById('register-email').value.trim();
      var password = document.getElementById('register-password').value;

      if (fullName.length < 2 || !email || email.indexOf('@') === -1 || password.length < 6) {
        errEl.textContent = 'Lütfen ad soyad (en az 2 karakter), geçerli e-posta ve en az 6 karakterli şifre girin.';
        errEl.classList.remove('hidden');
        return;
      }

      try {
        errEl.classList.add('hidden');
        var res = await global.ApiService.register({
          fullName: fullName,
          email: email,
          password: password
        });
        state.currentUser = res.user;
        updateAuthUI();
        closeModal('auth-modal');
        document.getElementById('register-form').reset();
        showToast('Kaydınız başarıyla tamamlandı!', 'success');
        await loadRecipesCatalog();
        if (state.activeSection === 'my-recipes') await loadMyRecipes();
      } catch (err) {
        errEl.textContent = err.message || 'Kayıt işlemi başarısız.';
        errEl.classList.remove('hidden');
      }
    });

    // Çıkış butonu
    document.getElementById('logout-btn').addEventListener('click', async function () {
      await global.ApiService.logout();
      stopMyRecipesPolling();
      previousMyRecipeStatuses = {};
      state.currentUser = null;
      state.myRecipes = [];
      state.pendingRecipes = [];
      document.getElementById('notebook-list').innerHTML = '';
      document.getElementById('calorie-entries-list').innerHTML = '';
      document.getElementById('favorites-grid').innerHTML = '';
      var myList = document.getElementById('my-recipes-list');
      if (myList) myList.innerHTML = '';
      updateAuthUI();
      showToast('Çıkış yapıldı.', 'success');
      await loadRecipesCatalog();
    });

    // Katalog arama & kategori filtresi
    document.getElementById('catalog-search-input').addEventListener('input', function (e) {
      state.catalogFilter.search = e.target.value.trim();
      state.catalogFilter.page = 1;
      global.clearTimeout(searchDebounceTimer);
      searchDebounceTimer = global.setTimeout(loadRecipesCatalog, 250);
    });

    document.getElementById('category-filter-pills').addEventListener('click', function (e) {
      var btn = e.target.closest('[data-category-id]');
      if (!btn) return;
      state.catalogFilter.categoryId = btn.getAttribute('data-category-id') || '';
      state.catalogFilter.page = 1;
      renderCategoryPills();
      loadRecipesCatalog();
    });

    document.getElementById('catalog-pagination').addEventListener('click', function (e) {
      if (e.target.id === 'page-prev-btn' && state.catalogFilter.page > 1) {
        state.catalogFilter.page -= 1;
        loadRecipesCatalog();
      } else if (e.target.id === 'page-next-btn' && state.catalogFilter.page < state.recipesPage.totalPages) {
        state.catalogFilter.page += 1;
        loadRecipesCatalog();
      }
    });

    // Kart tıklamaları (Tarifi İncele & Favori)
    document.addEventListener('click', function (e) {
      var openBtn = e.target.closest('[data-open-recipe]');
      if (openBtn) {
        openRecipeDetail(openBtn.getAttribute('data-open-recipe'));
        return;
      }

      var favBtn = e.target.closest('[data-fav-recipe-id]');
      if (favBtn) {
        var rId = favBtn.getAttribute('data-fav-recipe-id');
        var isFav = favBtn.getAttribute('data-is-fav') === '1';
        toggleFavorite(rId, isFav);
        return;
      }

      var missingBtn = e.target.closest('[data-add-missing-recipe]');
      if (missingBtn) {
        var recId = missingBtn.getAttribute('data-add-missing-recipe');
        var rawIds = missingBtn.getAttribute('data-missing-ids') || '';
        var parsedIds = rawIds
          .split(',')
          .map(function (s) { return Number(s); })
          .filter(function (n) { return Number.isFinite(n) && n > 0; });
        addMissingIngredientsToNotebook(recId, parsedIds);
      }
    });

    // Tarif detay porsiyon ve aksiyonlar
    document.getElementById('portion-dec-btn').addEventListener('click', function () {
      if (state.currentDetailServings > 1) {
        state.currentDetailServings -= 1;
        renderRecipeDetailModal();
      }
    });

    document.getElementById('portion-inc-btn').addEventListener('click', function () {
      if (state.currentDetailServings < 50) {
        state.currentDetailServings += 1;
        renderRecipeDetailModal();
      }
    });

    document.getElementById('detail-fav-btn').addEventListener('click', function () {
      if (!state.currentDetailRecipe) return;
      toggleFavorite(state.currentDetailRecipe.id, Boolean(state.currentDetailRecipe.isFavorite));
    });

    document.getElementById('detail-add-missing-btn').addEventListener('click', function () {
      if (!state.currentDetailRecipe) return;
      addMissingIngredientsToNotebook(state.currentDetailRecipe.id, null);
    });

    document.getElementById('detail-eat-today-btn').addEventListener('click', function () {
      if (!state.currentDetailRecipe) return;
      logRecipeEatenToday(state.currentDetailRecipe, state.currentDetailServings);
    });

    // Tamamlama modalı — yıldızlı puan & yorum gönderme
    document.getElementById('completion-star-picker').addEventListener('click', function (e) {
      var starBtn = e.target.closest('[data-star-value]');
      if (!starBtn) return;
      setCompletionRating(starBtn.getAttribute('data-star-value'));
    });

    document.getElementById('completion-open-login-btn').addEventListener('click', function () {
      closeModal('completion-review-modal');
      openAuthModal('login');
    });

    document.getElementById('completion-review-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      var errEl = document.getElementById('completion-review-error');
      if (!state.currentDetailRecipe) return;
      if (!state.currentUser) {
        closeModal('completion-review-modal');
        openAuthModal('login');
        return;
      }

      var comment = document.getElementById('completion-comment').value.trim();
      var rating = Number(document.getElementById('completion-rating-value').value) || 5;
      if (!comment) {
        errEl.textContent = 'Lütfen tarif hakkında kısa bir yorum yazın.';
        errEl.classList.remove('hidden');
        return;
      }

      try {
        errEl.classList.add('hidden');
        var recipeId = state.currentDetailRecipe.id;
        await global.ApiService.addReview(recipeId, {
          rating: rating,
          comment: comment
        });
        document.getElementById('completion-comment').value = '';
        closeModal('completion-review-modal');
        showToast('Teşekkürler! Puanınız ve yorumunuz kaydedildi.', 'success');
        await refreshRecipeDetailKeepingStep(recipeId);
        await loadRecipesCatalog();
      } catch (err) {
        errEl.textContent = err.message || 'Yorum gönderilemedi.';
        errEl.classList.remove('hidden');
      }
    });

    // Yorum gönderme & silme
    document.getElementById('review-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      if (!state.currentDetailRecipe) return;
      if (!state.currentUser) {
        openAuthModal('login');
        return;
      }

      var rating = Number(document.getElementById('review-rating').value);
      var comment = document.getElementById('review-comment').value.trim();
      if (!comment) {
        showToast('Lütfen yorum alanını doldurun.', 'error');
        return;
      }

      try {
        await global.ApiService.addReview(state.currentDetailRecipe.id, {
          rating: rating,
          comment: comment
        });
        document.getElementById('review-comment').value = '';
        showToast('Değerlendirmeniz kaydedildi.', 'success');
        await openRecipeDetail(state.currentDetailRecipe.id);
        await loadRecipesCatalog();
      } catch (err) {
        showToast(err.message || 'Yorum gönderilemedi.', 'error');
      }
    });

    document.getElementById('detail-reviews-list').addEventListener('click', async function (e) {
      var delBtn = e.target.closest('[data-delete-review-id]');
      if (!delBtn || !state.currentDetailRecipe) return;
      var reviewId = delBtn.getAttribute('data-delete-review-id');
      try {
        await global.ApiService.deleteReview(state.currentDetailRecipe.id, reviewId);
        showToast('Yorum silindi.', 'success');
        await openRecipeDetail(state.currentDetailRecipe.id);
        await loadRecipesCatalog();
      } catch (err) {
        showToast(err.message || 'Yorum silinemedi.', 'error');
      }
    });

    // Dolabımda Ne Var?
    document.getElementById('fridge-ingredient-search').addEventListener('input', function (e) {
      state.fridgeSearch = e.target.value;
      renderFridgeChips();
    });

    document.getElementById('fridge-chips-container').addEventListener('click', function (e) {
      var chip = e.target.closest('[data-fridge-ing-id]');
      if (!chip) return;
      var id = Number(chip.getAttribute('data-fridge-ing-id'));
      if (state.selectedFridgeIds.has(id)) {
        state.selectedFridgeIds.delete(id);
      } else {
        state.selectedFridgeIds.add(id);
      }
      renderFridgeChips();
    });

    document.getElementById('fridge-clear-btn').addEventListener('click', function () {
      state.selectedFridgeIds.clear();
      renderFridgeChips();
      document.getElementById('fridge-results-container').innerHTML =
        '<div class="empty-state"><p>Seçim temizlendi. Dolabınızdaki malzemeleri seçip eşleştirme yapabilirsiniz.</p></div>';
    });

    document.getElementById('fridge-match-btn').addEventListener('click', runFridgeMatch);

    // Alışveriş Not Defteri
    document.getElementById('notebook-add-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      if (!state.currentUser) {
        openAuthModal('login');
        return;
      }

      var itemName = document.getElementById('notebook-item-name').value.trim();
      var quantity = Number(document.getElementById('notebook-item-qty').value);
      var unit = document.getElementById('notebook-item-unit').value.trim();

      if (!itemName || !Number.isFinite(quantity) || quantity <= 0 || !unit) {
        showToast('Lütfen malzeme adı, 0’dan büyük miktar ve birim girin.', 'error');
        return;
      }

      try {
        await global.ApiService.addNotebookItem({
          itemName: itemName,
          quantity: quantity,
          unit: unit
        });
        document.getElementById('notebook-item-name').value = '';
        document.getElementById('notebook-item-qty').value = '1';
        showToast('Malzeme not defterine eklendi.', 'success');
        await loadNotebook();
      } catch (err) {
        showToast(err.message || 'Malzeme eklenemedi.', 'error');
      }
    });

    document.getElementById('notebook-list').addEventListener('change', async function (e) {
      var chk = e.target.closest('[data-toggle-notebook]');
      if (!chk) return;
      var id = chk.getAttribute('data-toggle-notebook');
      try {
        await global.ApiService.toggleNotebookItem(id);
        await loadNotebook();
      } catch (err) {
        showToast(err.message || 'Durum güncellenemedi.', 'error');
        await loadNotebook();
      }
    });

    document.getElementById('notebook-list').addEventListener('click', async function (e) {
      var delBtn = e.target.closest('[data-delete-notebook]');
      if (!delBtn) return;
      var id = delBtn.getAttribute('data-delete-notebook');
      try {
        await global.ApiService.deleteNotebookItem(id);
        showToast('Öğe listeden kaldırıldı.', 'success');
        await loadNotebook();
      } catch (err) {
        showToast(err.message || 'Öğe silinemedi.', 'error');
      }
    });

    // Kalori Takipçisi
    var calDateInput = document.getElementById('calorie-date-input');
    calDateInput.value = getLocalTodayDate();
    calDateInput.addEventListener('change', loadCalories);

    document.getElementById('calorie-recipe-select').addEventListener('change', function (e) {
      var opt = e.target.selectedOptions && e.target.selectedOptions[0];
      var nameInput = document.getElementById('calorie-food-name');
      var kcalInput = document.getElementById('calorie-kcal');
      if (opt && opt.value) {
        nameInput.value = opt.getAttribute('data-title') || '';
        kcalInput.value = opt.getAttribute('data-kcal') || '0';
      }
    });

    document.getElementById('calorie-add-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      if (!state.currentUser) {
        openAuthModal('login');
        return;
      }

      var recipeVal = document.getElementById('calorie-recipe-select').value;
      var foodName = document.getElementById('calorie-food-name').value.trim();
      var servings = Number(document.getElementById('calorie-servings').value);
      var kcal = Number(document.getElementById('calorie-kcal').value);
      var loggedDate = calDateInput.value || getLocalTodayDate();

      if (!Number.isFinite(servings) || servings <= 0) {
        showToast('Porsiyon miktarı 0’dan büyük olmalıdır.', 'error');
        return;
      }

      if (!recipeVal && (!foodName || !Number.isFinite(kcal) || kcal < 0)) {
        showToast('Lütfen kayıtlı bir tarif seçin veya geçerli yemek adı ve kalori girin.', 'error');
        return;
      }

      try {
        var payload = {
          servings: servings,
          loggedDate: loggedDate
        };
        if (recipeVal) {
          payload.recipeId = Number(recipeVal);
          if (foodName) payload.foodName = foodName;
          if (Number.isFinite(kcal) && kcal >= 0) payload.caloriesPerServing = Math.round(kcal);
        } else {
          payload.foodName = foodName;
          payload.caloriesPerServing = Math.round(kcal);
        }

        await global.ApiService.addCalorieEntry(payload);
        showToast('Kalori kaydı eklendi.', 'success');
        document.getElementById('calorie-recipe-select').value = '';
        document.getElementById('calorie-food-name').value = '';
        await loadCalories();
      } catch (err) {
        showToast(err.message || 'Kalori kaydı eklenemedi.', 'error');
      }
    });

    document.getElementById('calorie-entries-list').addEventListener('click', async function (e) {
      var delBtn = e.target.closest('[data-delete-calorie]');
      if (!delBtn) return;
      var id = delBtn.getAttribute('data-delete-calorie');
      try {
        await global.ApiService.deleteCalorieEntry(id);
        showToast('Kalori kaydı silindi.', 'success');
        await loadCalories();
      } catch (err) {
        showToast(err.message || 'Kayıt silinemedi.', 'error');
      }
    });

    // Admin Sekmeleri ve Formları
    document.querySelectorAll('[data-admin-tab]').forEach(function (tabBtn) {
      tabBtn.addEventListener('click', function () {
        var tabName = tabBtn.getAttribute('data-admin-tab');
        state.activeAdminTab = tabName;
        document.querySelectorAll('[data-admin-tab]').forEach(function (b) {
          b.classList.toggle('active', b === tabBtn);
        });
        document.querySelectorAll('.admin-panel').forEach(function (panel) {
          panel.classList.toggle('hidden', panel.id !== 'admin-panel-' + tabName);
        });
      });
    });

    document.getElementById('admin-add-ingredient-row').addEventListener('click', function () {
      addAdminIngredientRow();
    });

    document.getElementById('admin-recipe-ingredients-rows').addEventListener('click', function (e) {
      if (e.target.classList.contains('admin-remove-ing-row')) {
        var rows = document.getElementById('admin-recipe-ingredients-rows');
        if (rows.children.length > 1) {
          e.target.closest('.ingredient-row-item').remove();
        } else {
          showToast('Tarif için en az bir malzeme satırı bulunmalıdır.', 'error');
        }
      }
    });

    document.getElementById('admin-recipe-cancel-edit').addEventListener('click', resetAdminRecipeForm);
    document.getElementById('admin-category-cancel-edit').addEventListener('click', resetAdminCategoryForm);
    document.getElementById('admin-ingredient-cancel-edit').addEventListener('click', resetAdminIngredientForm);

    // Görsel seçici ve önizleme (Bilgisayardan Seç + URL)
    bindImagePicker('user');
    bindImagePicker('admin');

    // Kullanıcı: Tarif Öner / Kendi Tarifini Ekle
    document.getElementById('user-add-ingredient-row').addEventListener('click', function () {
      addUserIngredientRow();
    });

    document.getElementById('user-recipe-ingredients-rows').addEventListener('click', function (e) {
      if (e.target.classList.contains('admin-remove-ing-row')) {
        var rows = document.getElementById('user-recipe-ingredients-rows');
        if (rows.children.length > 1) {
          e.target.closest('.ingredient-row-item').remove();
        } else {
          showToast('Tarif için en az bir malzeme satırı bulunmalıdır.', 'error');
        }
      }
    });

    document.getElementById('user-recipe-cancel-edit').addEventListener('click', resetUserRecipeForm);

    document.getElementById('my-recipes-list').addEventListener('click', async function (e) {
      var editBtn = e.target.closest('[data-edit-my-recipe]');
      if (!editBtn) return;
      var recId = editBtn.getAttribute('data-edit-my-recipe');
      try {
        var detail = await global.ApiService.getRecipeById(recId);
        document.getElementById('user-recipe-id').value = detail.id;
        document.getElementById('user-recipe-form-title').textContent = 'Tarifi Düzenle: ' + detail.title;
        document.getElementById('user-recipe-submit-btn').textContent = 'Düzelt ve Yeniden İncelemeye Gönder';
        document.getElementById('user-recipe-cancel-edit').classList.remove('hidden');
        document.getElementById('user-recipe-title').value = detail.title;
        document.getElementById('user-recipe-category').value = String(detail.categoryId);
        document.getElementById('user-recipe-prep').value = detail.prepTimeMinutes;
        document.getElementById('user-recipe-cook').value = detail.cookTimeMinutes;
        document.getElementById('user-recipe-servings').value = detail.servings;
        document.getElementById('user-recipe-calories').value = detail.caloriesPerServing;
        document.getElementById('user-recipe-image').value = detail.imageUrl || '';
        updateImagePreview('user', detail.imageUrl || '');
        document.getElementById('user-recipe-desc').value = detail.description || '';
        document.getElementById('user-recipe-instructions').value = detail.instructions || '';

        var rowsEl = document.getElementById('user-recipe-ingredients-rows');
        rowsEl.innerHTML = '';
        if (Array.isArray(detail.ingredients) && detail.ingredients.length > 0) {
          detail.ingredients.forEach(function (ing) {
            addUserIngredientRow(ing);
          });
        } else {
          addUserIngredientRow();
        }
        document.getElementById('user-recipe-form').scrollIntoView({ behavior: 'smooth' });
      } catch (err) {
        showToast(err.message || 'Tarif düzenleme için yüklenemedi.', 'error');
      }
    });

    document.getElementById('user-recipe-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      if (!state.currentUser) {
        openAuthModal('login');
        return;
      }

      var editId = document.getElementById('user-recipe-id').value;
      var title = document.getElementById('user-recipe-title').value.trim();
      var categoryId = Number(document.getElementById('user-recipe-category').value);
      var prepTimeMinutes = Number(document.getElementById('user-recipe-prep').value);
      var cookTimeMinutes = Number(document.getElementById('user-recipe-cook').value);
      var servings = Number(document.getElementById('user-recipe-servings').value);
      var caloriesPerServing = Number(document.getElementById('user-recipe-calories').value);
      var imageUrl = document.getElementById('user-recipe-image').value.trim() || null;
      var description = document.getElementById('user-recipe-desc').value.trim();
      var instructions = document.getElementById('user-recipe-instructions').value.trim();

      var ingredients = collectIngredientRowsPayload('#user-recipe-ingredients-rows');
      if (!ingredients) return;

      if (!title || !categoryId || !description || !instructions || servings < 1) {
        showToast('Lütfen zorunlu tarif alanlarını eksiksiz doldurun.', 'error');
        return;
      }

      var payload = {
        title: title,
        description: description,
        instructions: instructions,
        prepTimeMinutes: prepTimeMinutes,
        cookTimeMinutes: cookTimeMinutes,
        servings: servings,
        caloriesPerServing: caloriesPerServing,
        imageUrl: imageUrl,
        categoryId: categoryId,
        ingredients: ingredients
      };

      try {
        if (editId) {
          await global.ApiService.updateMyRecipe(editId, payload);
          showToast('Tarifiniz güncellendi ve yeniden otomatik incelemeye alındı (~1 dk).', 'success');
        } else {
          await global.ApiService.submitRecipe(payload);
          showToast('Tarifiniz kaydedildi! ~1 dakika içinde otomatik incelenip sonucu burada gösterilecektir.', 'success');
        }
        resetUserRecipeForm();
        await Promise.all([loadIngredients(), loadMyRecipes(), loadRecipesCatalog()]);
        if (isAdmin()) {
          await refreshPendingCountBadge();
        }
      } catch (err) {
        showToast(err.message || 'Tarif gönderilemedi.', 'error');
      }
    });

    // Admin: Tarif Kaydet / Güncelle
    document.getElementById('admin-recipe-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      if (!isAdmin()) return;

      var id = document.getElementById('admin-recipe-id').value;
      var title = document.getElementById('admin-recipe-title').value.trim();
      var categoryId = Number(document.getElementById('admin-recipe-category').value);
      var prepTimeMinutes = Number(document.getElementById('admin-recipe-prep').value);
      var cookTimeMinutes = Number(document.getElementById('admin-recipe-cook').value);
      var servings = Number(document.getElementById('admin-recipe-servings').value);
      var caloriesPerServing = Number(document.getElementById('admin-recipe-calories').value);
      var imageUrl = document.getElementById('admin-recipe-image').value.trim() || null;
      var description = document.getElementById('admin-recipe-desc').value.trim();
      var instructions = document.getElementById('admin-recipe-instructions').value.trim();

      var ingredients = collectIngredientRowsPayload('#admin-recipe-ingredients-rows');
      if (!ingredients) return;

      if (!title || !categoryId || !description || !instructions || servings < 1) {
        showToast('Lütfen zorunlu tarif alanlarını eksiksiz doldurun.', 'error');
        return;
      }

      var payload = {
        title: title,
        description: description,
        instructions: instructions,
        prepTimeMinutes: prepTimeMinutes,
        cookTimeMinutes: cookTimeMinutes,
        servings: servings,
        caloriesPerServing: caloriesPerServing,
        imageUrl: imageUrl,
        categoryId: categoryId,
        ingredients: ingredients
      };

      try {
        if (id) {
          await global.ApiService.updateRecipe(id, payload);
          showToast('Tarif güncellendi.', 'success');
        } else {
          await global.ApiService.createRecipe(payload);
          showToast('Yeni tarif eklendi.', 'success');
        }
        resetAdminRecipeForm();
        await Promise.all([loadIngredients(), loadAdminData(), loadRecipesCatalog()]);
      } catch (err) {
        showToast(err.message || 'Tarif kaydedilemedi.', 'error');
      }
    });

    // Admin: Kategori Kaydet / Güncelle
    document.getElementById('admin-category-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      if (!isAdmin()) return;

      var id = document.getElementById('admin-category-id').value;
      var name = document.getElementById('admin-category-name').value.trim();
      var description = document.getElementById('admin-category-desc').value.trim() || null;

      if (!name) {
        showToast('Kategori adı zorunludur.', 'error');
        return;
      }

      try {
        if (id) {
          await global.ApiService.updateCategory(id, { name: name, description: description });
          showToast('Kategori güncellendi.', 'success');
        } else {
          await global.ApiService.createCategory({ name: name, description: description });
          showToast('Kategori eklendi.', 'success');
        }
        resetAdminCategoryForm();
        await loadAdminData();
      } catch (err) {
        showToast(err.message || 'Kategori kaydedilemedi.', 'error');
      }
    });

    // Admin: Malzeme Kaydet / Güncelle
    document.getElementById('admin-ingredient-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      if (!isAdmin()) return;

      var id = document.getElementById('admin-ingredient-id').value;
      var name = document.getElementById('admin-ingredient-name').value.trim();
      var defaultUnit = document.getElementById('admin-ingredient-unit').value.trim();
      var caloriesPer100g = Number(document.getElementById('admin-ingredient-kcal').value);

      if (!name || !defaultUnit || !Number.isFinite(caloriesPer100g) || caloriesPer100g < 0) {
        showToast('Geçerli malzeme adı, birim ve kalori değeri girin.', 'error');
        return;
      }

      try {
        var payload = {
          name: name,
          defaultUnit: defaultUnit,
          caloriesPer100g: caloriesPer100g
        };
        if (id) {
          await global.ApiService.updateIngredient(id, payload);
          showToast('Malzeme güncellendi.', 'success');
        } else {
          await global.ApiService.createIngredient(payload);
          showToast('Malzeme eklendi.', 'success');
        }
        resetAdminIngredientForm();
        await loadAdminData();
      } catch (err) {
        showToast(err.message || 'Malzeme kaydedilemedi.', 'error');
      }
    });

    // Admin tablo ve onay aksiyonları
    document.getElementById('section-admin').addEventListener('click', async function (e) {
      var approveBtn = e.target.closest('[data-admin-approve-recipe]');
      if (approveBtn) {
        var appId = approveBtn.getAttribute('data-admin-approve-recipe');
        try {
          await global.ApiService.approveRecipe(appId);
          showToast('Tarif onaylandı ve katalogda yayınlandı.', 'success');
          await loadAdminData();
          await loadRecipesCatalog();
          if (state.currentUser) await loadMyRecipes();
        } catch (err) {
          showToast(err.message || 'Tarif onaylanamadı.', 'error');
        }
        return;
      }

      var rejectBtn = e.target.closest('[data-admin-reject-recipe]');
      if (rejectBtn) {
        var rejId = rejectBtn.getAttribute('data-admin-reject-recipe');
        try {
          await global.ApiService.rejectRecipe(rejId);
          showToast('Tarif reddedildi.', 'success');
          await loadAdminData();
          if (state.currentUser) await loadMyRecipes();
        } catch (err) {
          showToast(err.message || 'Tarif reddedilemedi.', 'error');
        }
        return;
      }

      var editRecipeBtn = e.target.closest('[data-admin-edit-recipe]');
      if (editRecipeBtn) {
        var recId = editRecipeBtn.getAttribute('data-admin-edit-recipe');
        try {
          var detail = await global.ApiService.getRecipeById(recId);
          document.getElementById('admin-recipe-id').value = detail.id;
          document.getElementById('admin-recipe-form-title').textContent = 'Tarifi Düzenle: ' + detail.title;
          document.getElementById('admin-recipe-cancel-edit').classList.remove('hidden');
          document.getElementById('admin-recipe-title').value = detail.title;
          document.getElementById('admin-recipe-category').value = String(detail.categoryId);
          document.getElementById('admin-recipe-prep').value = detail.prepTimeMinutes;
          document.getElementById('admin-recipe-cook').value = detail.cookTimeMinutes;
          document.getElementById('admin-recipe-servings').value = detail.servings;
          document.getElementById('admin-recipe-calories').value = detail.caloriesPerServing;
          document.getElementById('admin-recipe-image').value = detail.imageUrl || '';
          updateImagePreview('admin', detail.imageUrl || '');
          document.getElementById('admin-recipe-desc').value = detail.description || '';
          document.getElementById('admin-recipe-instructions').value = detail.instructions || '';

          var rowsEl = document.getElementById('admin-recipe-ingredients-rows');
          rowsEl.innerHTML = '';
          if (Array.isArray(detail.ingredients) && detail.ingredients.length > 0) {
            detail.ingredients.forEach(function (ing) {
              addAdminIngredientRow(ing);
            });
          } else {
            addAdminIngredientRow();
          }
          document.getElementById('admin-recipe-form').scrollIntoView({ behavior: 'smooth' });
        } catch (err) {
          showToast(err.message || 'Tarif yüklenemedi.', 'error');
        }
        return;
      }

      var delRecipeBtn = e.target.closest('[data-admin-del-recipe]');
      if (delRecipeBtn) {
        var delRecId = delRecipeBtn.getAttribute('data-admin-del-recipe');
        try {
          await global.ApiService.deleteRecipe(delRecId);
          showToast('Tarif silindi.', 'success');
          await loadAdminData();
          await loadRecipesCatalog();
        } catch (err) {
          showToast(err.message || 'Tarif silinemedi.', 'error');
        }
        return;
      }

      var editCatBtn = e.target.closest('[data-admin-edit-cat]');
      if (editCatBtn) {
        var catId = Number(editCatBtn.getAttribute('data-admin-edit-cat'));
        var cat = state.categories.find(function (c) { return Number(c.id) === catId; });
        if (cat) {
          document.getElementById('admin-category-id').value = cat.id;
          document.getElementById('admin-category-form-title').textContent = 'Kategoriyi Düzenle';
          document.getElementById('admin-category-cancel-edit').classList.remove('hidden');
          document.getElementById('admin-category-name').value = cat.name;
          document.getElementById('admin-category-desc').value = cat.description || '';
        }
        return;
      }

      var delCatBtn = e.target.closest('[data-admin-del-cat]');
      if (delCatBtn) {
        try {
          await global.ApiService.deleteCategory(delCatBtn.getAttribute('data-admin-del-cat'));
          showToast('Kategori silindi.', 'success');
          await loadAdminData();
        } catch (err) {
          showToast(err.message || 'Kategori silinemedi.', 'error');
        }
        return;
      }

      var editIngBtn = e.target.closest('[data-admin-edit-ing]');
      if (editIngBtn) {
        var ingId = Number(editIngBtn.getAttribute('data-admin-edit-ing'));
        var ing = state.ingredients.find(function (i) { return Number(i.id) === ingId; });
        if (ing) {
          document.getElementById('admin-ingredient-id').value = ing.id;
          document.getElementById('admin-ingredient-form-title').textContent = 'Malzemeyi Düzenle';
          document.getElementById('admin-ingredient-cancel-edit').classList.remove('hidden');
          document.getElementById('admin-ingredient-name').value = ing.name;
          document.getElementById('admin-ingredient-unit').value = ing.defaultUnit;
          document.getElementById('admin-ingredient-kcal').value = ing.caloriesPer100g;
        }
        return;
      }

      var delIngBtn = e.target.closest('[data-admin-del-ing]');
      if (delIngBtn) {
        try {
          await global.ApiService.deleteIngredient(delIngBtn.getAttribute('data-admin-del-ing'));
          showToast('Malzeme silindi.', 'success');
          await loadAdminData();
        } catch (err) {
          showToast(err.message || 'Malzeme silinemedi.', 'error');
        }
      }
    });
  }

  async function init() {
    bindEvents();

    if (global.KitchenTimer) {
      global.KitchenTimer.init({
        onComplete: function () {
          showToast('Mutfak zamanlayıcısı tamamlandı! Yemeğinizi kontrol edebilirsiniz.', 'success');
        }
      });
    }

    if (global.KitchenConverter) {
      global.KitchenConverter.init(showToast);
    }

    await bootstrapAuth();
    await Promise.all([loadCategories(), loadIngredients(), loadRecipesCatalog(), loadAllRecipesForSelect()]);
  }

  document.addEventListener('DOMContentLoaded', init);

  global.AltinKasikApp = {
    navigateToSection: navigateToSection,
    openRecipeDetail: openRecipeDetail
  };
})(window);
