(() => {
  try {
    const user = document.querySelector('meta[name="sigav-user"]')?.content || 'anon';
    const theme = localStorage.getItem('sigav.theme') || 'light';
    document.documentElement.dataset.bsTheme = theme === 'dark' ? 'dark' : 'light';
    // Sin elección guardada se usa la paleta declarada en _Layout.cshtml.
    const paleta = localStorage.getItem('sigav.color');
    if (/^[a-z]+$/.test(paleta || '')) document.documentElement.dataset.paleta = paleta;
    if (matchMedia('(min-width: 992px)').matches)
      document.documentElement.dataset.sidebar = localStorage.getItem('sigav.sidebar.' + user) === 'collapsed' ? 'collapsed' : 'expanded';
  } catch { /* El modo privado no debe impedir la navegación. */ }
})();
