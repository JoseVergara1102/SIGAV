(() => {
  'use strict';
  function related(form, parentSelector, childSelector, attribute) {
    const parent = form.querySelector(parentSelector), child = form.querySelector(childSelector);
    if (!parent || !child) return;
    const options = [...child.options].map(o => o.cloneNode(true));
    function refresh() {
      const value = child.value;
      const filtered = options.filter(o => !o.value || o.dataset[attribute] === parent.value).map(o => o.cloneNode(true));
      child.replaceChildren(...filtered);
      if (filtered.some(o => o.value === value)) child.value = value;
      else child.value = filtered.some(o => !o.value) ? '' : filtered[0]?.value || '';
    }
    parent.addEventListener('change', refresh); refresh();
  }
  document.querySelectorAll('[data-ticket-form]').forEach(form => {
    related(form, '[data-ticket-area]', '[data-ticket-category]', 'area');
    related(form, '[data-ticket-area]', '[data-ticket-agent]', 'area');
    related(form, '[data-ticket-sede]', '[data-ticket-dependencia]', 'sede');
  });
})();
