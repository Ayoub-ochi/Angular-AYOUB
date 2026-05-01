window.SmartSearch = {

  // ── VOICE SEARCH ──────────────────────────────────
  _recognition: null,
  _dotnetRef: null,

  startVoice: function (dotnetRef) {
    this._dotnetRef = dotnetRef;
    const SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (!SpeechRecognition) {
      dotnetRef.invokeMethodAsync('OnVoiceError', 'Voice search is not supported in this browser.');
      return false;
    }
    if (this._recognition) {
      this._recognition.abort();
    }
    this._recognition = new SpeechRecognition();
    this._recognition.lang = 'en-US';
    this._recognition.interimResults = false;
    this._recognition.maxAlternatives = 1;

    this._recognition.onresult = (event) => {
      const transcript = event.results[0][0].transcript;
      dotnetRef.invokeMethodAsync('OnVoiceResult', transcript);
    };
    this._recognition.onerror = (event) => {
      dotnetRef.invokeMethodAsync('OnVoiceError', event.error);
    };
    this._recognition.onend = () => {
      dotnetRef.invokeMethodAsync('OnVoiceEnd');
    };
    this._recognition.start();
    return true;
  },

  stopVoice: function () {
    if (this._recognition) {
      this._recognition.abort();
      this._recognition = null;
    }
  },

  isVoiceSupported: function () {
    return !!(window.SpeechRecognition || window.webkitSpeechRecognition);
  },

  // ── IMAGE DRAG AND DROP ───────────────────────────
  initImageDrop: function (dropZoneId, dotnetRef) {
    const zone = document.getElementById(dropZoneId);
    if (!zone) return;

    zone.addEventListener('dragover', (e) => {
      e.preventDefault();
      zone.classList.add('af-drop-active');
    });
    zone.addEventListener('dragleave', () => {
      zone.classList.remove('af-drop-active');
    });
    zone.addEventListener('drop', (e) => {
      e.preventDefault();
      zone.classList.remove('af-drop-active');
      const file = e.dataTransfer.files[0];
      if (file) SmartSearch._processImageFile(file, dotnetRef);
    });
  },

  _processImageFile: function (file, dotnetRef) {
    const allowed = ['image/jpeg', 'image/png', 'image/webp'];
    if (!allowed.includes(file.type)) {
      dotnetRef.invokeMethodAsync('OnImageError', 'Only JPG, PNG, and WEBP images are supported.');
      return;
    }
    if (file.size > 5 * 1024 * 1024) {
      dotnetRef.invokeMethodAsync('OnImageError', 'Image must be under 5MB.');
      return;
    }
    const reader = new FileReader();
    reader.onload = (e) => {
      const base64 = e.target.result.split(',')[1];
      dotnetRef.invokeMethodAsync('OnImageReady', base64, file.type, file.name);
    };
    reader.readAsDataURL(file);
  },

  readInputFile: function (inputId, dotnetRef) {
    const input = document.getElementById(inputId);
    if (!input || !input.files[0]) return;
    SmartSearch._processImageFile(input.files[0], dotnetRef);
  },

  // ── UTILITIES ─────────────────────────────────────
  focusInput: function (inputId) {
    const el = document.getElementById(inputId);
    if (el) el.focus();
  },

  scrollChatToBottom: function (id) {
    const el = document.getElementById(id);
    if (el) el.scrollTop = el.scrollHeight;
  }
};
