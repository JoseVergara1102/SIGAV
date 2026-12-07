(() => {
    document.querySelectorAll('[data-access-row]').forEach(row => {
        const profile = row.querySelector('[data-access-profile]');
        const flag = name => row.querySelector(`[data-access-flag="${name}"]`);
        function update() {
            const p = profile.selectedIndex, team = p >= 2, agent = p >= 3, admin = p === 4;
            const allowed = { crear: p > 0, asignar: admin, transferir: admin && flag('asignar').checked, internos: agent, indicadores: team, exportar: team && flag('indicadores').checked, cancelar: agent };
            Object.entries(allowed).forEach(([name, enabled]) => {
                const input = flag(name);
                input.disabled = !enabled;
                if (!enabled) input.checked = false;
            });
        }
        row.addEventListener('change', update);
        update();
    });
})();
