document.querySelectorAll('[data-dialog]').forEach((button) => {
    button.addEventListener('click', () => {
        const dialog = document.getElementById(button.dataset.dialog);
        if (dialog) dialog.showModal();
    });
});

document.querySelectorAll('[data-close]').forEach((button) => {
    button.addEventListener('click', () => button.closest('dialog').close());
});

document.querySelectorAll('[data-search]').forEach((input) => {
    input.addEventListener('input', () => {
        const table = document.getElementById(input.dataset.search);
        if (!table) return;
        const query = input.value.trim();
        table.querySelectorAll('tbody tr').forEach((row) => {
            row.hidden = !row.textContent.includes(query);
        });
    });
});
