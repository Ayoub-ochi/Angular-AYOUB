window.AsteelTutorial = {

  _tour: null,

  init: function (employeeId, fullName, role, forceRestart) {
    this._employeeId = employeeId;
    this._fullName = fullName;
    this._role = role;

    if (forceRestart) {
      this._launchTour();
      return;
    }

    fetch('/api/tutorial/status?employeeId=' + employeeId, { credentials: 'include' })
      .then(r => r.json())
      .then(data => {
        if (!data.completed) {
          this._launchTour();
        }
      })
      .catch(() => {
      });
  },

  _markComplete: function () {
    fetch('/api/tutorial/complete', {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ employeeId: this._employeeId })
    }).catch(() => { });
  },

  _launchTour: function () {
    const self = this;
    if (this._tour) {
      this._tour.cancel();
    }

    this._tour = new Shepherd.Tour({
      useModalOverlay: true,
      defaultStepOptions: {
        cancelIcon: { enabled: true },
        scrollTo: { behavior: 'smooth', block: 'center' },
        modalOverlayOpeningPadding: 6,
        modalOverlayOpeningRadius: 8,
        popperOptions: {
          modifiers: [{ name: 'offset', options: { offset: [0, 14] } }]
        },
        buttons: [
          {
            text: 'Passer le tutoriel',
            secondary: true,
            action: function () {
              self._markComplete();
              self._tour.cancel();
            }
          },
          {
            text: 'Suivant →',
            action: function () { self._tour.next(); }
          }
        ]
      }
    });

    this._tour.on('show', function (event) {
      const stepCount = self._tour.steps.length;
      const currentIdx = self._tour.steps.indexOf(event.step);

      const existing = document.querySelector('.shepherd-progress');
      if (existing) existing.remove();

      const dotsEl = document.createElement('div');
      dotsEl.className = 'shepherd-progress';

      for (let i = 0; i < stepCount; i++) {
        const dot = document.createElement('div');
        dot.className = 'shepherd-progress-dot' +
          (i === currentIdx ? ' shepherd-progress-dot-active' : '');
        dotsEl.appendChild(dot);
      }

      const footer = document.querySelector('.shepherd-footer');
      if (footer) footer.parentNode.insertBefore(dotsEl, footer);
    });

    this._tour.on('complete', () => { self._markComplete(); });
    this._tour.on('cancel', () => { self._markComplete(); });

    this._tour.addStep({
      id: 'welcome',
      title: 'Bienvenue dans l’inventaire IT AsteelFlash',
      text: `Bonjour <strong>${this._fullName}</strong> ! 👋<br><br>
             Vous êtes connecté en tant que <em>${this._role}</em>.<br>
             Ce guide rapide présente les principales fonctionnalités.
             Vous pouvez le quitter à tout moment.`,
      attachTo: { element: '.logo-container', on: 'right' },
      buttons: [
        {
          text: 'Passer le tutoriel',
          secondary: true,
          action: () => { self._markComplete(); self._tour.cancel(); }
        },
        { text: 'Commencer →', action: () => self._tour.next() }
      ]
    });

    this._tour.addStep({
      id: 'sidebar',
      title: 'Menu de navigation',
      text: 'Utilisez ce menu latéral pour accéder aux modules.<br><br>' +
        'Les sections visibles dépendent de votre rôle. ' +
        'La page active est mise en surbrillance.',
      attachTo: { element: '.rz-panel-menu', on: 'right' }
    });

    const dashboardRoles = ['SuperAdmin', 'Admin', 'Purchasing'];
    if (dashboardRoles.includes(this._role)) {
      this._tour.addStep({
        id: 'dashboard',
        title: 'Tableau de bord',
        text: 'Le tableau de bord offre une vue en temps réel sur :<br>' +
          '• Le stock total<br>• Les affectations actives<br>' +
          '• Les demandes en attente<br>• Les alertes de stock faible et les graphiques.',
        attachTo: { element: '[href=""]', on: 'right' }
      });
    }

    const materialsRoles = ['SuperAdmin', 'Admin', 'Purchasing', 'PDR'];
    if (materialsRoles.includes(this._role)) {
      this._tour.addStep({
        id: 'materials',
        title: 'Stock IT — Vue matériels',
        text: 'Consultez et recherchez tous les matériels du stock IT ici.<br><br>' +
          'Survolez une ligne pour afficher un aperçu rapide.<br>' +
          'Cliquez sur une ligne pour ouvrir la fiche détaillée.',
        attachTo: { element: '[href="/materials-view-interface"]', on: 'right' }
      });
    }

    const searchEl = document.getElementById('afSearchInput') ||
      document.querySelector('.af-search-bar');
    if (searchEl) {
      this._tour.addStep({
        id: 'search',
        title: 'Recherche intelligente',
        text: 'Recherchez des matériels par nom, numéro de série ou type — ' +
          'les résultats s’affichent pendant la saisie.<br><br>' +
          '🎤 Cliquez sur l’icône <strong>micro</strong> pour une recherche vocale.<br>' +
          '📷 Cliquez sur l’icône <strong>appareil photo</strong> pour une recherche par image.',
        attachTo: { element: '.af-search-wrapper', on: 'bottom' }
      });
    }

    if (['SuperAdmin', 'Purchasing'].includes(this._role)) {
      this._tour.addStep({
        id: 'requests',
        title: 'Demandes d’achat',
        text: 'Gérez ici les demandes d’achat des équipes IT.<br><br>' +
          'Vous pouvez les examiner, les approuver ou associer des offres fournisseurs.',
        attachTo: { element: '[href="/purchase-page"]', on: 'right' }
      });
    }

    if (['SuperAdmin', 'Admin'].includes(this._role)) {
      this._tour.addStep({
        id: 'assignments',
        title: 'Affectations matériels',
        text: 'Suivez les matériels affectés aux employés ou aux projets.<br><br>' +
          'Consultez l’historique et gérez les restitutions depuis ce module.',
        attachTo: { element: '[href="assignments-interface"]', on: 'right' }
      });
    }

    const fabEl = document.querySelector('.af-chat-fab');
    if (fabEl) {
      this._tour.addStep({
        id: 'chatbot',
        title: 'Assistant IA',
        text: 'Cliquez sur ce bouton pour ouvrir l’assistant IA.<br><br>' +
          'Exemples de questions :<br>' +
          '• « Quels matériels sont en stock faible ? »<br>' +
          '• « Affiche les demandes en attente ce mois-ci »<br>' +
          '• « Quel type de matériel est le plus utilisé ? »',
        attachTo: { element: '.af-chat-fab', on: 'left' }
      });
    }

    this._tour.addStep({
      id: 'finish',
      title: 'C’est terminé ! 🎉',
      text: 'Vous pouvez relancer ce guide à tout moment via le lien<br>' +
        '<strong>Aide → Relancer le tutoriel</strong> en bas du menu latéral.<br><br>' +
        'Pour toute question, utilisez le bouton d’assistant en bas à droite.',
      attachTo: { element: '.footer-container', on: 'top' },
      buttons: [
        {
          text: 'Terminer',
          action: () => self._tour.complete()
        }
      ]
    });

    setTimeout(() => {
      self._tour.start();
    }, 800);
  },

  restart: function (employeeId, fullName, role) {
    this.init(employeeId, fullName, role, true);
  }
};
