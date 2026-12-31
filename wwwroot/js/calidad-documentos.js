// Selección de documentos para marcarlos como leídos o aprobarlos en lote.
(() => {
  const todos = document.getElementById('docTodos'), total = document.getElementById('docLoteTotal'); if (!todos || !total) return;
  const casillas = [...document.querySelectorAll('input[form="docLote"][name="ids"]')];
  const pintar = () => { const n = casillas.filter(c => c.checked).length;
    document.querySelectorAll('[data-lote]').forEach(b => { b.disabled = n === 0; });
    todos.checked = n > 0 && n === casillas.length; todos.indeterminate = n > 0 && n < casillas.length; todos.disabled = casillas.length === 0;
    total.textContent = n === 0 ? 'Selecciona documentos de la lista.' : n === 1 ? '1 seleccionado' : n + ' seleccionados'; };
  todos.addEventListener('change', () => { casillas.forEach(c => { c.checked = todos.checked; }); pintar(); });
  casillas.forEach(c => c.addEventListener('change', pintar)); pintar();
})();
