// Aplicación instalable y sin conexión (F013, specs/011-instalable-sin-conexion/contracts/pwa.md):
// registra el trabajador de servicio, avisa de las versiones nuevas y guarda el aviso de instalar del
// navegador para el botón «Instalar». Es un script clásico que se carga antes de Blazor.
(function () {
  var state = { updateReady: false, canInstall: false, isIos: false, isStandalone: false, isAndroid: false, isInstalled: false };
  var subscribers = {};
  var returnWatchers = {};
  var nextId = 1;

  function notifyReturn() {
    Object.keys(returnWatchers).forEach(function (id) {
      returnWatchers[id].invokeMethodAsync('OnReturned').catch(function () { });
    });
  }

  document.addEventListener('visibilitychange', function () {
    if (document.visibilityState === 'visible') notifyReturn();
  });
  window.addEventListener('online', notifyReturn);
  var installEvent = null;
  var registration = null;

  var ua = navigator.userAgent || '';
  // El iPad moderno se presenta como Mac, pero con pantalla táctil.
  state.isIos = /iPhone|iPad|iPod/i.test(ua) || (/Macintosh/.test(ua) && navigator.maxTouchPoints > 1);
  // Muchas tabletas y el modo «Sitio de escritorio» se presentan como Linux, pero con pantalla táctil.
  state.isAndroid = /Android/i.test(ua) || (/Linux/.test(ua) && navigator.maxTouchPoints > 1);

  function standalone() {
    return (window.matchMedia && window.matchMedia('(display-mode: standalone)').matches) || navigator.standalone === true;
  }

  state.isStandalone = standalone();

  function snapshot() {
    return {
      updateReady: state.updateReady, canInstall: state.canInstall, isIos: state.isIos,
      isStandalone: state.isStandalone, isAndroid: state.isAndroid, isInstalled: state.isInstalled
    };
  }

  function notify() {
    Object.keys(subscribers).forEach(function (id) {
      subscribers[id].invokeMethodAsync('OnPwaState', snapshot()).catch(function () { });
    });
  }

  function set(changes) {
    var changed = false;
    Object.keys(changes).forEach(function (key) {
      if (state[key] !== changes[key]) {
        state[key] = changes[key];
        changed = true;
      }
    });
    if (changed) notify();
  }

  window.addEventListener('beforeinstallprompt', function (event) {
    // Se guarda para el botón «Instalar» de la página de inicio (FR-010).
    event.preventDefault();
    installEvent = event;
    set({ canInstall: true, isInstalled: false });
  });

  window.addEventListener('appinstalled', function () {
    installEvent = null;
    set({ canInstall: false, isInstalled: true });
  });

  if (window.matchMedia) {
    var query = window.matchMedia('(display-mode: standalone)');
    if (query.addEventListener) {
      query.addEventListener('change', function () { set({ isStandalone: standalone() }); });
    }
  }

  // Hay una versión nueva esperando y la página ya estaba bajo una anterior (FR-008).
  function watch(worker) {
    if (!worker) return;
    function check() {
      if (worker.state === 'installed' && navigator.serviceWorker.controller) set({ updateReady: true });
    }
    check();
    worker.addEventListener('statechange', check);
  }

  if ('serviceWorker' in navigator) {
    var hadController = !!navigator.serviceWorker.controller;
    navigator.serviceWorker.addEventListener('controllerchange', function () {
      // Cambió la versión que manda: se recarga para no mezclar archivos de dos versiones (FR-007).
      if (hadController) window.location.reload();
      hadController = true;
    });

    document.addEventListener('visibilitychange', function () {
      if (document.visibilityState === 'visible' && registration) registration.update().catch(function () { });
    });
  }

  // Se registra con la primera suscripción, cuando la aplicación ya se ve: tras `load`, la copia
  // competía con la descarga de Blazor (FR-013, revisión independiente).
  var registering = false;
  function register() {
    if (registering || !('serviceWorker' in navigator)) return;
    registering = true;
    navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' }).then(function (reg) {
      registration = reg;
      watch(reg.waiting);
      // La comprobación al abrir la página pudo empezar antes de este punto.
      watch(reg.installing);
      reg.addEventListener('updatefound', function () { watch(reg.installing); });
    }).catch(function () {
      // Sin trabajador (modo privado, navegador sin soporte): la aplicación funciona con conexión.
    });
  }

  window.hackmasterPwa = {
    subscribe: function (dotnetRef) {
      var id = nextId++;
      subscribers[id] = dotnetRef;
      register();
      dotnetRef.invokeMethodAsync('OnPwaState', snapshot()).catch(function () { });
      return id;
    },
    unsubscribe: function (id) {
      delete subscribers[id];
    },
    // Avisa al volver a la aplicación (la pestaña vuelve a verse) o al recuperar la conexión, para
    // traer los cambios de la cuenta (F006 FR-006). La aplicación limita cada cuánto pregunta.
    watchReturn: function (dotnetRef) {
      var id = nextId++;
      returnWatchers[id] = dotnetRef;
      return id;
    },
    unwatchReturn: function (id) {
      delete returnWatchers[id];
    },
    install: function () {
      if (!installEvent) return Promise.resolve(false);
      var event = installEvent;
      installEvent = null;
      // El estado cambia con la respuesta: antes, la nota de Android asomaría detrás del diálogo.
      // Si entretanto llega otro aviso del navegador, el botón sigue.
      return event.prompt().then(function () { return event.userChoice; }).then(function (choice) {
        var accepted = choice.outcome === 'accepted';
        set({ canInstall: !accepted && !!installEvent, isInstalled: accepted });
        return accepted;
      }, function (error) {
        set({ canInstall: !!installEvent });
        throw error;
      });
    },
    applyUpdate: function () {
      if (registration && registration.waiting) {
        registration.waiting.postMessage({ type: 'SKIP_WAITING' });
      } else {
        // Otra pestaña ya la aplicó: basta con recargar.
        window.location.reload();
      }
    },
    isOffline: function () {
      return navigator.onLine === false;
    }
  };
})();
