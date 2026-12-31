/*
 * Mutfak Ölçü Dönüştürücü Modülü
 * ApiService üzerinden GET /api/tools/convert uç noktasını çağırır.
 */
(function (global) {
  'use strict';

  var UNIT_LABELS = {
    bardak: 'su bardağı',
    yemek_kasigi: 'yemek kaşığı',
    tatli_kasigi: 'tatlı kaşığı',
    gram: 'gram',
    ml: 'ml',
    litre: 'litre'
  };

  function init(notifyFn) {
    var form = document.getElementById('converter-form');
    var valueInput = document.getElementById('conv-value');
    var ingredientSelect = document.getElementById('conv-ingredient');
    var fromSelect = document.getElementById('conv-from-unit');
    var toSelect = document.getElementById('conv-to-unit');
    var swapBtn = document.getElementById('conv-swap-btn');
    var resultValueEl = document.getElementById('conv-result-value');
    var resultDescEl = document.getElementById('conv-result-desc');

    if (!form || !valueInput || !fromSelect || !toSelect || !ingredientSelect) {
      return;
    }

    async function runConversion() {
      var raw = valueInput.value;
      var num = Number(raw);

      if (raw === '' || !Number.isFinite(num) || num < 0) {
        if (typeof notifyFn === 'function') {
          notifyFn('Lütfen 0 veya daha büyük geçerli bir miktar girin.', 'error');
        }
        resultValueEl.textContent = 'Geçersiz Değer';
        resultDescEl.textContent = 'Miktar 0 veya pozitif bir sayı olmalıdır.';
        return;
      }

      var fromUnit = fromSelect.value;
      var toUnit = toSelect.value;
      var ingredientType = ingredientSelect.value;

      try {
        resultValueEl.textContent = 'Hesaplanıyor...';
        var res = await global.ApiService.convertUnits(num, fromUnit, toUnit, ingredientType);
        var formatted = Number(res.resultValue).toLocaleString('tr-TR', {
          maximumFractionDigits: 2
        });
        var unitLabel = UNIT_LABELS[res.toUnit] || res.toUnit;
        resultValueEl.textContent = formatted + ' ' + unitLabel;
        resultDescEl.textContent = res.description || '';
      } catch (err) {
        resultValueEl.textContent = 'Hata';
        resultDescEl.textContent = err.message || 'Dönüşüm yapılamadı.';
        if (typeof notifyFn === 'function') {
          notifyFn(err.message || 'Ölçü dönüşümü başarısız.', 'error');
        }
      }
    }

    form.addEventListener('submit', function (e) {
      e.preventDefault();
      runConversion();
    });

    if (swapBtn) {
      swapBtn.addEventListener('click', function () {
        var temp = fromSelect.value;
        fromSelect.value = toSelect.value;
        toSelect.value = temp;
        runConversion();
      });
    }

    [ingredientSelect, fromSelect, toSelect].forEach(function (el) {
      el.addEventListener('change', function () {
        if (valueInput.value !== '' && Number(valueInput.value) >= 0) {
          runConversion();
        }
      });
    });

    // İlk açılışta örnek dönüşümü yükle
    runConversion();
  }

  global.KitchenConverter = {
    init: init
  };
})(window);
