/*
 * Mutfak Zamanlayıcısı Modülü
 * Başlat - Duraklat - Sıfırla kontrollerini ve tarif süresine göre ön yüklemeyi yönetir.
 */
(function (global) {
  'use strict';

  var intervalId = null;
  var totalSeconds = 15 * 60;
  var remainingSeconds = 15 * 60;
  var isRunning = false;
  var onCompleteCallback = null;

  var els = {
    display: null,
    progressBar: null,
    minutesInput: null,
    startBtn: null,
    pauseBtn: null,
    resetBtn: null,
    statusText: null
  };

  function formatTime(seconds) {
    var safe = Math.max(0, Math.floor(seconds));
    var mins = Math.floor(safe / 60);
    var secs = safe % 60;
    return String(mins).padStart(2, '0') + ':' + String(secs).padStart(2, '0');
  }

  function playBeep() {
    try {
      var AudioCtx = global.AudioContext || global.webkitAudioContext;
      if (!AudioCtx) {
        return;
      }
      var ctx = new AudioCtx();
      var osc = ctx.createOscillator();
      var gain = ctx.createGain();
      osc.type = 'sine';
      osc.frequency.setValueAtTime(660, ctx.currentTime);
      gain.gain.setValueAtTime(0.08, ctx.currentTime);
      gain.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + 0.6);
      osc.connect(gain);
      gain.connect(ctx.destination);
      osc.start();
      osc.stop(ctx.currentTime + 0.6);
    } catch (_) {
      // Ses çalınamazsa sessizce devam et
    }
  }

  function render() {
    if (els.display) {
      els.display.textContent = formatTime(remainingSeconds);
    }
    if (els.progressBar) {
      var pct = totalSeconds > 0 ? ((totalSeconds - remainingSeconds) / totalSeconds) * 100 : 0;
      els.progressBar.style.width = Math.min(100, Math.max(0, pct)).toFixed(1) + '%';
    }
  }

  function setStatus(text) {
    if (els.statusText) {
      els.statusText.textContent = text;
    }
  }

  function stopInterval() {
    if (intervalId !== null) {
      global.clearInterval(intervalId);
      intervalId = null;
    }
    isRunning = false;
  }

  function start() {
    if (isRunning) {
      return;
    }

    if (remainingSeconds <= 0) {
      var mins = parseInt(els.minutesInput ? els.minutesInput.value : '15', 10);
      if (!Number.isFinite(mins) || mins < 1) {
        mins = 1;
        if (els.minutesInput) {
          els.minutesInput.value = '1';
        }
      }
      totalSeconds = mins * 60;
      remainingSeconds = totalSeconds;
    }

    isRunning = true;
    setStatus('Çalışıyor...');
    render();

    intervalId = global.setInterval(function () {
      remainingSeconds -= 1;
      render();

      if (remainingSeconds <= 0) {
        stopInterval();
        remainingSeconds = 0;
        render();
        setStatus('Süre doldu!');
        playBeep();
        if (typeof onCompleteCallback === 'function') {
          onCompleteCallback();
        }
      }
    }, 1000);
  }

  function pause() {
    if (!isRunning) {
      return;
    }
    stopInterval();
    setStatus('Duraklatıldı');
  }

  function reset(customMinutes) {
    stopInterval();
    var raw = customMinutes !== undefined ? customMinutes : (els.minutesInput ? els.minutesInput.value : 15);
    var mins = parseInt(raw, 10);
    if (!Number.isFinite(mins) || mins < 1) {
      mins = 1;
    }
    if (mins > 300) {
      mins = 300;
    }
    if (els.minutesInput) {
      els.minutesInput.value = String(mins);
    }
    totalSeconds = mins * 60;
    remainingSeconds = totalSeconds;
    setStatus('Hazır');
    render();
  }

  function init(options) {
    var opts = options || {};
    onCompleteCallback = opts.onComplete || null;

    els.display = document.getElementById('timer-display');
    els.progressBar = document.getElementById('timer-progress-bar');
    els.minutesInput = document.getElementById('timer-minutes-input');
    els.startBtn = document.getElementById('timer-start-btn');
    els.pauseBtn = document.getElementById('timer-pause-btn');
    els.resetBtn = document.getElementById('timer-reset-btn');
    els.statusText = document.getElementById('timer-status-text');

    if (els.startBtn) {
      els.startBtn.addEventListener('click', start);
    }
    if (els.pauseBtn) {
      els.pauseBtn.addEventListener('click', pause);
    }
    if (els.resetBtn) {
      els.resetBtn.addEventListener('click', function () {
        reset();
      });
    }
    if (els.minutesInput) {
      els.minutesInput.addEventListener('change', function () {
        if (!isRunning) {
          reset(els.minutesInput.value);
        }
      });
    }

    reset(15);
  }

  global.KitchenTimer = {
    init: init,
    start: start,
    pause: pause,
    reset: reset,
    prefillMinutes: function (minutes) {
      var safeMins = Number(minutes) > 0 ? Math.round(Number(minutes)) : 15;
      reset(safeMins);
    },
    getState: function () {
      return {
        isRunning: isRunning,
        remainingSeconds: remainingSeconds,
        totalSeconds: totalSeconds
      };
    }
  };
})(window);
