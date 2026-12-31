/*
 * Altın Kaşık — Bağımsız Adım Adım Pişirme Sayfası (cook.html)
 */
(function (global) {
  'use strict';

  var state = {
    recipe: null,
    currentUser: null,
    servings: 1,
    steps: [],
    stepIndex: 0,
    completed: false,
    rating: 5
  };

  function escapeHtml(value) {
    if (value === null || value === undefined) return '';
    return String(value)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function isSafeImageUrl(url) {
    if (!url || typeof url !== 'string') return false;
    var trimmed = url.trim();
    if (/^https?:\/\//i.test(trimmed)) return true;
    if (trimmed.indexOf('..') !== -1) return false;
    if (trimmed.charAt(0) === '/' && trimmed.charAt(1) !== '/') return true;
    return /^assets\/[a-zA-Z0-9._\-\/]+$/.test(trimmed);
  }

  function formatQuantity(qty) {
    var num = Number(qty);
    if (!Number.isFinite(num)) return '0';
    return (Math.round(num * 100) / 100).toLocaleString('tr-TR', { maximumFractionDigits: 2 });
  }

  function showToast(message, type) {
    var container = document.getElementById('toast-container');
    if (!container) return;
    var toast = document.createElement('div');
    toast.className = 'toast ' + (type === 'error' ? 'toast-error' : type === 'success' ? 'toast-success' : '');
    toast.textContent = message;
    container.appendChild(toast);
    global.setTimeout(function () {
      if (toast.parentNode) toast.parentNode.removeChild(toast);
    }, 3800);
  }

  function parseInstructionSteps(rawInstructions) {
    var text = String(rawInstructions || '').trim();
    if (!text) return ['Hazırlanış bilgisi henüz eklenmemiş.'];

    var lines = text
      .split(/\r?\n+/)
      .map(function (line) { return line.trim(); })
      .filter(function (line) { return line.length > 0; });

    if (lines.length === 1 && /\s\d+[.)]\s/.test(lines[0])) {
      var inlineParts = lines[0]
        .split(/(?=\b\d+[.)]\s)/)
        .map(function (part) { return part.trim(); })
        .filter(function (part) { return part.length > 0; });
      if (inlineParts.length > 1) lines = inlineParts;
    }

    return lines
      .map(function (line) {
        return line
          .replace(/^(?:adım\s*\d+\s*[:.\-–)]\s*)/i, '')
          .replace(/^\d+\s*[.)\-–]\s+/, '')
          .replace(/^[\-*•]\s+/, '')
          .trim();
      })
      .filter(function (line) { return line.length > 0; });
  }

  function renderVisualMarkup(imageUrl, title) {
    var safeTitle = escapeHtml(title || 'Altın Kaşık');
    var fallback = '<img src="assets/fallback-recipe.svg" alt="' + safeTitle + ' — yedek görsel" class="recipe-fallback-img" />';
    if (isSafeImageUrl(imageUrl)) {
      var trimmed = imageUrl.trim();
      var src = /^https?:\/\//i.test(trimmed) ? trimmed : (trimmed.charAt(0) === '/' ? trimmed.slice(1) : trimmed);
      return (
        '<img src="' + escapeHtml(src) + '" alt="' + safeTitle + '"' +
        ' onerror="this.onerror=null;this.style.display=\'none\';var fb=this.nextElementSibling;if(fb)fb.style.display=\'flex\';" />' +
        '<span class="recipe-fallback-wrap" style="display:none;">' + fallback + '</span>'
      );
    }
    return '<span class="recipe-fallback-wrap">' + fallback + '</span>';
  }

  function renderIngredients() {
    var recipe = state.recipe;
    if (!recipe) return;
    var baseServings = Math.max(1, Number(recipe.servings) || 1);
    var ratio = state.servings / baseServings;

    document.getElementById('cook-current-servings').textContent = String(state.servings);
    document.getElementById('cook-kcal-total').textContent =
      Math.round((recipe.caloriesPerServing || 0) * state.servings) + ' kcal';

    var listEl = document.getElementById('cook-ingredients-list');
    var ings = Array.isArray(recipe.ingredients) ? recipe.ingredients : [];
    if (ings.length === 0) {
      listEl.innerHTML = '<li>Malzeme bilgisi bulunmuyor.</li>';
      return;
    }

    listEl.innerHTML = ings
      .map(function (ing) {
        var note = ing.notes ? ' (' + escapeHtml(ing.notes) + ')' : '';
        return (
          '<li><span><strong>' + escapeHtml(ing.ingredientName) + '</strong>' + note + '</span>' +
          '<span>' + escapeHtml(formatQuantity(Number(ing.quantity) * ratio)) + ' ' + escapeHtml(ing.unit) + '</span></li>'
        );
      })
      .join('');
  }

  function renderStepper() {
    var steps = state.steps;
    var total = steps.length || 1;
    if (state.stepIndex < 0) state.stepIndex = 0;
    if (state.stepIndex >= total) state.stepIndex = total - 1;

    var idx = state.stepIndex;
    document.getElementById('cook-step-counter').textContent = 'Adım ' + (idx + 1) + ' / ' + total;
    document.getElementById('cook-step-progress').style.width = Math.round(((idx + 1) / total) * 100) + '%';
    document.getElementById('cook-active-badge').textContent = 'Adım ' + (idx + 1);
    document.getElementById('cook-active-text').textContent = steps[idx] || '';
    document.getElementById('cook-complete-banner').classList.toggle('hidden', !state.completed);

    var dotsEl = document.getElementById('cook-step-dots');
    dotsEl.innerHTML = steps
      .map(function (_, i) {
        var cls = 'step-dot';
        if (i === idx) cls += ' is-active';
        else if (i < idx || state.completed) cls += ' is-done';
        return (
          '<button type="button" class="' + cls + '" data-step-index="' + i +
          '" role="tab" aria-selected="' + (i === idx ? 'true' : 'false') +
          '" aria-label="Adım ' + (i + 1) + '">' + (i + 1) + '</button>'
        );
      })
      .join('');

    var prevBtn = document.getElementById('cook-prev-btn');
    var nextBtn = document.getElementById('cook-next-btn');
    prevBtn.disabled = idx === 0;

    if (idx === total - 1) {
      nextBtn.textContent = state.completed ? 'Baştan Başla ↺' : 'Tarifi Tamamla ✓';
      nextBtn.classList.toggle('btn-success-soft', state.completed);
      nextBtn.classList.toggle('btn-primary', !state.completed);
    } else {
      nextBtn.textContent = 'Sonraki Adım →';
      nextBtn.classList.remove('btn-success-soft');
      nextBtn.classList.add('btn-primary');
    }
  }

  function openModal(id) {
    var modal = document.getElementById(id);
    if (!modal) return;
    modal.classList.remove('hidden');
    document.body.style.overflow = 'hidden';
  }

  function closeModal(id) {
    var modal = document.getElementById(id);
    if (!modal) return;
    modal.classList.add('hidden');
    document.body.style.overflow = '';
  }

  function setRating(rating) {
    var val = Math.max(1, Math.min(5, Number(rating) || 5));
    state.rating = val;
    document.getElementById('completion-rating-value').value = String(val);

    var labels = {
      1: '1 / 5 — Geliştirilmeli',
      2: '2 / 5 — Orta',
      3: '3 / 5 — İyi',
      4: '4 / 5 — Çok İyi',
      5: '5 / 5 — Harika!'
    };
    document.getElementById('completion-rating-label').textContent = labels[val] || labels[5];
    document.querySelectorAll('#completion-star-picker .star-btn').forEach(function (btn) {
      var sv = Number(btn.getAttribute('data-star-value'));
      btn.classList.toggle('active', sv <= val);
      btn.setAttribute('aria-pressed', sv === val ? 'true' : 'false');
    });
  }

  function openCompletionModal() {
    var recipe = state.recipe;
    if (!recipe) return;

    document.getElementById('completion-recipe-title').textContent = '"' + recipe.title + '" tarifini tamamladınız!';
    var formEl = document.getElementById('completion-review-form');
    var authPrompt = document.getElementById('completion-auth-prompt');
    var errEl = document.getElementById('completion-review-error');
    errEl.classList.add('hidden');

    if (recipe.isApproved === false) {
      formEl.classList.add('hidden');
      authPrompt.querySelector('p').textContent = 'Bu tarif henüz onay sürecinde olduğu için puan ve yorum kaydı kapalıdır.';
      authPrompt.classList.remove('hidden');
    } else if (state.currentUser) {
      setRating(5);
      document.getElementById('completion-comment').value = '';
      formEl.classList.remove('hidden');
      authPrompt.classList.add('hidden');
    } else {
      authPrompt.querySelector('p').textContent = 'Yorum bırakmak ve puan vermek için giriş yapın.';
      formEl.classList.add('hidden');
      authPrompt.classList.remove('hidden');
    }

    openModal('completion-review-modal');
  }

  function showError(message) {
    document.getElementById('cook-loading').classList.add('hidden');
    document.getElementById('cook-workspace').classList.add('hidden');
    document.getElementById('cook-error-text').textContent = message;
    document.getElementById('cook-error').classList.remove('hidden');
  }

  function goPrev() {
    if (state.stepIndex > 0) {
      state.stepIndex -= 1;
      state.completed = false;
      renderStepper();
    }
  }

  function goNext() {
    if (state.stepIndex < state.steps.length - 1) {
      state.stepIndex += 1;
      renderStepper();
    } else if (!state.completed) {
      state.completed = true;
      renderStepper();
      openCompletionModal();
    } else {
      state.stepIndex = 0;
      state.completed = false;
      renderStepper();
    }
  }

  function bindEvents() {
    document.getElementById('cook-prev-btn').addEventListener('click', goPrev);
    document.getElementById('cook-next-btn').addEventListener('click', goNext);

    document.getElementById('cook-step-dots').addEventListener('click', function (e) {
      var dot = e.target.closest('[data-step-index]');
      if (!dot) return;
      var idx = Number(dot.getAttribute('data-step-index'));
      if (Number.isInteger(idx) && idx >= 0 && idx < state.steps.length) {
        state.stepIndex = idx;
        if (idx < state.steps.length - 1) state.completed = false;
        renderStepper();
      }
    });

    document.getElementById('cook-portion-dec').addEventListener('click', function () {
      if (state.servings > 1) {
        state.servings -= 1;
        renderIngredients();
      }
    });

    document.getElementById('cook-portion-inc').addEventListener('click', function () {
      if (state.servings < 50) {
        state.servings += 1;
        renderIngredients();
      }
    });

    document.querySelectorAll('[data-close-modal]').forEach(function (el) {
      el.addEventListener('click', function () {
        closeModal(el.getAttribute('data-close-modal'));
      });
    });

    document.getElementById('completion-star-picker').addEventListener('click', function (e) {
      var btn = e.target.closest('[data-star-value]');
      if (btn) setRating(btn.getAttribute('data-star-value'));
    });

    document.getElementById('completion-review-form').addEventListener('submit', async function (e) {
      e.preventDefault();
      var errEl = document.getElementById('completion-review-error');
      var comment = document.getElementById('completion-comment').value.trim();
      var rating = Number(document.getElementById('completion-rating-value').value) || 5;

      if (!comment) {
        errEl.textContent = 'Lütfen tarif hakkında kısa bir yorum yazın.';
        errEl.classList.remove('hidden');
        return;
      }

      try {
        errEl.classList.add('hidden');
        await global.ApiService.addReview(state.recipe.id, { rating: rating, comment: comment });
        document.getElementById('completion-comment').value = '';
        closeModal('completion-review-modal');
        showToast('Teşekkürler! Puanınız ve yorumunuz kaydedildi.', 'success');
      } catch (err) {
        errEl.textContent = err.message || 'Yorum gönderilemedi.';
        errEl.classList.remove('hidden');
      }
    });

    document.addEventListener('keydown', function (e) {
      var tag = (e.target && e.target.tagName) ? e.target.tagName.toLowerCase() : '';
      var isTyping = tag === 'input' || tag === 'textarea' || tag === 'select';
      if (e.key === 'Escape') {
        closeModal('completion-review-modal');
        return;
      }
      if (isTyping || !state.recipe) return;
      var modalOpen = !document.getElementById('completion-review-modal').classList.contains('hidden');
      if (modalOpen) return;

      if (e.key === 'ArrowRight') goNext();
      else if (e.key === 'ArrowLeft') goPrev();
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

    var params = new URLSearchParams(global.location.search);
    var id = params.get('id');
    if (!id || !/^\d+$/.test(id)) {
      showError('Geçerli bir tarif bağlantısı bulunamadı.');
      return;
    }

    if (global.ApiService.getToken()) {
      try {
        state.currentUser = await global.ApiService.getMe();
      } catch (_) {
        global.ApiService.clearToken();
        state.currentUser = null;
      }
    }

    try {
      var recipe = await global.ApiService.getRecipeById(id);
      state.recipe = recipe;
      state.servings = Math.max(1, Number(recipe.servings) || 1);
      state.steps = parseInstructionSteps(recipe.instructions);
      state.stepIndex = 0;
      state.completed = false;

      document.title = recipe.title + ' — Adım Adım Pişirme | Altın Kaşık';
      document.getElementById('cook-category').textContent = recipe.categoryName || 'Türk Mutfağı';
      document.getElementById('cook-title').textContent = recipe.title;
      document.getElementById('cook-description').textContent = recipe.description || '';
      var totalMins = (Number(recipe.prepTimeMinutes) || 0) + (Number(recipe.cookTimeMinutes) || 0);
      document.getElementById('cook-total-time').textContent = totalMins + ' dk';
      document.getElementById('cook-calories').textContent = (recipe.caloriesPerServing || 0) + ' kcal/porsiyon';
      document.getElementById('cook-step-total-pill').textContent = state.steps.length + ' adım';
      document.getElementById('cook-hero-media').innerHTML = renderVisualMarkup(recipe.imageUrl, recipe.title);

      renderIngredients();
      renderStepper();

      if (global.KitchenTimer) {
        var timerMins = Number(recipe.cookTimeMinutes) || Number(recipe.prepTimeMinutes) || 15;
        global.KitchenTimer.prefillMinutes(timerMins);
      }

      document.getElementById('cook-loading').classList.add('hidden');
      document.getElementById('cook-workspace').classList.remove('hidden');
    } catch (err) {
      showError((err && err.message) || 'Tarif yüklenemedi.');
    }
  }

  document.addEventListener('DOMContentLoaded', init);
})(window);
