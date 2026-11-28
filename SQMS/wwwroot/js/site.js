// SQMS front-end behaviour. Plain JavaScript, no framework: every feature is
// switched on by a data-* attribute in the Razor views.
(function () {
  'use strict';

  const $ = (selector, root = document) => root.querySelector(selector);
  const $$ = (selector, root = document) => Array.from(root.querySelectorAll(selector));

  // ----- User menu and mobile navigation -----
  const menuButton = $('#user-menu-btn');
  const menu = $('#user-menu-dropdown');
  if (menuButton && menu) {
    const setMenu = (open) => {
      menu.classList.toggle('hidden', !open);
      menuButton.setAttribute('aria-expanded', String(open));
      const chevron = $('#user-menu-chevron');
      if (chevron) chevron.classList.toggle('rotate-180', open);
    };
    menuButton.addEventListener('click', (e) => { e.stopPropagation(); setMenu(menu.classList.contains('hidden')); });
    document.addEventListener('click', (e) => { if (!menu.contains(e.target)) setMenu(false); });
    document.addEventListener('keydown', (e) => { if (e.key === 'Escape') setMenu(false); });
  }

  const mobileToggle = $('#mobile-menu-toggle');
  const mobileDrawer = $('#mobile-nav-drawer');
  if (mobileToggle && mobileDrawer) {
    mobileToggle.addEventListener('click', () => {
      const open = mobileDrawer.classList.toggle('hidden') === false;
      mobileToggle.setAttribute('aria-expanded', String(open));
    });
  }

  // ----- Show / hide password -----
  $$('[data-toggle-password]').forEach((button) => {
    button.addEventListener('click', () => {
      const input = document.getElementById(button.dataset.togglePassword);
      const icon = $('.material-symbols-outlined', button);
      if (!input) return;
      const reveal = input.type === 'password';
      input.type = reveal ? 'text' : 'password';
      button.setAttribute('aria-label', reveal ? 'Hide password' : 'Show password');
      if (icon) icon.textContent = reveal ? 'visibility_off' : 'visibility';
    });
  });

  // ----- Live password rule hints on the registration form -----
  const ruleList = $('[data-password-rules]');
  if (ruleList) {
    const input = document.getElementById(ruleList.dataset.passwordRules);
    const tests = {
      length: (v) => v.length >= 8,
      upper: (v) => /[A-Z]/.test(v),
      number: (v) => /[0-9]/.test(v)
    };
    const update = () => {
      $$('[data-rule]', ruleList).forEach((item) => {
        const ok = tests[item.dataset.rule](input.value);
        item.classList.toggle('text-success', ok);
        item.classList.toggle('text-text-secondary', !ok);
        $('.material-symbols-outlined', item).textContent = ok ? 'check_circle' : 'radio_button_unchecked';
      });
    };
    if (input) { input.addEventListener('input', update); update(); }
  }

  // ----- Character counters -----
  $$('[data-counter-for]').forEach((counter) => {
    const field = document.getElementById(counter.dataset.counterFor);
    if (!field) return;
    const max = field.getAttribute('maxlength') || counter.dataset.max;
    const update = () => { counter.textContent = field.value.length + ' / ' + max; };
    field.addEventListener('input', update);
    update();
  });

  // ----- Filter bars: submit when a select changes, or shortly after typing -----
  $$('form[data-autosubmit]').forEach((form) => {
    let timer;
    $$('select', form).forEach((select) => select.addEventListener('change', () => form.submit()));
    $$('input[type="search"]', form).forEach((input) => {
      input.addEventListener('input', () => { clearTimeout(timer); timer = setTimeout(() => form.submit(), 450); });
      // Keep the caret at the end after the page reloads with the search text.
      if (input.value && document.activeElement === document.body && form.dataset.focusSearch === 'true') {
        input.focus(); input.setSelectionRange(input.value.length, input.value.length);
      }
    });
  });

  // ----- Dialogs and the slide-over drawer (native <dialog>) -----
  const fillDialog = (dialog, values) => {
    Object.entries(values).forEach(([key, value]) => {
      $$('[name="' + key + '"]', dialog).forEach((field) => {
        if (field.type === 'checkbox') field.checked = Boolean(value);
        else field.value = value === null || value === undefined ? '' : value;
      });
      $$('[data-bind="' + key + '"]', dialog).forEach((el) => { el.textContent = value; });
    });
  };

  $$('[data-dialog-open]').forEach((trigger) => {
    trigger.addEventListener('click', () => {
      const dialog = document.getElementById(trigger.dataset.dialogOpen);
      if (!dialog) return;
      if (trigger.dataset.values) fillDialog(dialog, JSON.parse(trigger.dataset.values));
      dialog.showModal();
      const first = $('[autofocus], input:not([type="hidden"]):not([type="checkbox"]), select, textarea', dialog);
      if (first) first.focus();
      // Role-dependent fields in the user drawer.
      dialog.dispatchEvent(new CustomEvent('dialog:opened'));
    });
  });

  $$('[data-dialog-close]').forEach((button) => {
    button.addEventListener('click', () => button.closest('dialog').close());
  });

  // Clicking the dim backdrop closes a dialog.
  $$('dialog').forEach((dialog) => {
    dialog.addEventListener('click', (e) => { if (e.target === dialog) dialog.close(); });
    if (dialog.hasAttribute('data-open-on-load')) dialog.showModal();
  });

  // ----- User drawer: show registration number or department depending on the role -----
  const roleSelect = $('#uf-role');
  if (roleSelect) {
    const apply = () => {
      const role = roleSelect.value;
      $('#uf-reg-wrap').classList.toggle('hidden', role !== 'Student');
      $('#uf-dept-wrap').classList.toggle('hidden', role !== 'Staff');
    };
    roleSelect.addEventListener('change', apply);
    $('#user-drawer').addEventListener('dialog:opened', apply);
    apply();
  }

  // ----- Staff composer: Reply / Internal note switch -----
  $$('[data-composer]').forEach((form) => {
    const textarea = $('textarea', form);
    const submit = $('[data-composer-submit]', form);
    const hint = $('[data-composer-hint]', form);
    const apply = () => {
      const internal = $('input[name="IsInternalNote"]:checked', form)?.value === 'true';
      form.classList.toggle('border-accent-brass', internal);
      form.classList.toggle('border-dashed', internal);
      if (submit) submit.textContent = internal ? 'Save Internal Note' : 'Send Reply';
      if (hint) hint.classList.toggle('hidden', !internal);
      if (textarea) textarea.placeholder = internal ? 'Write a note only staff can see...' : 'Write a reply the student will see...';
    };
    $$('input[name="IsInternalNote"]', form).forEach((radio) => radio.addEventListener('change', apply));
    apply();
  });

  // ----- Double-submit protection and toasts -----
  $$('form').forEach((form) => {
    form.addEventListener('submit', () => {
      $$('button[type="submit"]', form).forEach((b) => { setTimeout(() => { b.disabled = true; }, 0); });
    });
  });

  // Re-enable buttons if the page is restored from the back/forward cache.
  window.addEventListener('pageshow', (e) => {
    if (e.persisted) $$('button[type="submit"]').forEach((b) => { b.disabled = false; });
  });

  $$('[data-toast]').forEach((toast) => {
    setTimeout(() => toast.remove(), 6000);
    const close = $('[data-toast-close]', toast);
    if (close) close.addEventListener('click', () => toast.remove());
  });

  // Scroll the conversation to the newest message.
  const thread = $('[data-thread]');
  if (thread && thread.dataset.scroll === 'true') {
    const last = thread.lastElementChild;
    if (last && window.location.hash === '#reply') last.scrollIntoView({ block: 'nearest' });
  }
})();
