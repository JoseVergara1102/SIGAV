(() => {
  try {
    const user = document.querySelector('meta[name="sigav-user"]')?.content || 'anon';
    const theme = localStorage.getItem('sigav.theme') || 'light';
    document.documentElement.dataset.bsTheme = theme === 'dark' ? 'dark' : 'light';
    if (matchMedia('(min-width: 992px)').matches)
      document.documentElement.dataset.sidebar = localStorage.getItem('sigav.sidebar.' + user) === 'collapsed' ? 'collapsed' : 'expanded';
  } catch { /* El modo privado no debe impedir la navegación. */ }
})();
