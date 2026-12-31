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

function showDemoMessage(message) {
    const toast = document.getElementById('demo-toast');
    if (!toast) {
        alert(message);
        return;
    }
    toast.textContent = message;
    toast.hidden = false;
    window.setTimeout(() => { toast.hidden = true; }, 6500);
}

document.querySelectorAll('input[list]').forEach((input) => {
    input.addEventListener('input', () => {
        const list = document.getElementById(input.getAttribute('list'));
        const matches = Array.from(list.options).some((option) => option.value === input.value);
        input.setCustomValidity(input.value && !matches ? 'یک مورد از فهرست انتخاب کنید.' : '');
    });
});

document.querySelectorAll('.demo-form').forEach((form) => {
    form.addEventListener('submit', (event) => {
        event.preventDefault();
        form.closest('dialog').close();
        showDemoMessage('اطلاعات نمونه تأیید شد؛ ثبت واقعی انجام نشده است.');
    });
});

document.querySelectorAll('[data-deactivate]').forEach((button) => {
    button.addEventListener('click', () => {
        const row = button.closest('tr');
        if (!confirm(`غیرفعال کردن «${row.cells[0].textContent}» در نمونه انجام شود؟`)) return;
        row.querySelector('.badge').textContent = 'غیرفعال';
        button.disabled = true;
    });
});

const ledgerTable = document.getElementById('ledger-table');
if (ledgerTable) {
    const rows = Array.from(ledgerTable.tBodies[0].rows);
    const filters = ['ledger-search', 'ledger-year', 'ledger-from', 'ledger-to', 'ledger-resource']
        .map((id) => document.getElementById(id));
    const resource = new URLSearchParams(window.location.search).get('resource');
    if (resource && Array.from(filters[4].options).some((option) => option.value === resource)) {
        filters[4].value = resource;
    }
    let page = 1;
    const pageSize = 3;
    function renderLedger() {
        const [search, year, from, to, selectedResource] = filters.map((input) => input.value.trim());
        const visible = rows.filter((row) => row.textContent.includes(search)
            && (!year || row.dataset.year === year)
            && (!from || row.dataset.date >= from)
            && (!to || row.dataset.date <= to)
            && (!selectedResource || row.dataset.resource === selectedResource));
        const pageCount = Math.max(1, Math.ceil(visible.length / pageSize));
        page = Math.min(page, pageCount);
        rows.forEach((row) => { row.hidden = true; });
        visible.slice((page - 1) * pageSize, page * pageSize).forEach((row) => { row.hidden = false; });
        document.getElementById('page-count').textContent = `${visible.length} گردش`;
        document.getElementById('page-number').textContent = `صفحه ${page} از ${pageCount}`;
        document.getElementById('page-prev').disabled = page === 1;
        document.getElementById('page-next').disabled = page === pageCount;
    }
    filters.forEach((input) => input.addEventListener('input', () => { page = 1; renderLedger(); }));
    document.getElementById('page-prev').addEventListener('click', () => { page--; renderLedger(); });
    document.getElementById('page-next').addEventListener('click', () => { page++; renderLedger(); });
    renderLedger();

    let selectedReverse = null;
    document.querySelectorAll('[data-reverse]').forEach((button) => button.addEventListener('click', () => {
        selectedReverse = button;
        document.getElementById('reverse-form').showModal();
    }));
    document.getElementById('confirm-reverse').addEventListener('click', () => {
        selectedReverse.disabled = true;
        selectedReverse.textContent = 'معکوس شد';
        document.getElementById('reverse-form').close();
        showDemoMessage('معکوس‌سازی در نمونه نمایش داده شد؛ سند واقعی ثبت نشده است.');
    });
    ledgerTable.addEventListener('demo-movement', (event) => {
        const movement = event.detail;
        const row = ledgerTable.tBodies[0].insertRow(0);
        row.dataset.date = movement.date;
        row.dataset.year = '1405';
        row.dataset.resource = movement.resourceKey;
        row.dataset.origin = 'payment';
        const values = [movement.date, movement.resource, movement.description, movement.party,
            'عملیات نمونه', movement.incoming, movement.outgoing, 'محاسبه‌شده در نمونه'];
        values.forEach((value) => { row.insertCell().textContent = value; });
        row.insertCell().textContent = 'نمونه جدید';
        rows.unshift(row);
        page = 1;
        renderLedger();
    });
}

const paymentForm = document.getElementById('payment-demo');
if (paymentForm) {
    const balances = {
        'فروشگاه آریا': 'طلب ما: ۵۴٬۰۰۰٬۰۰۰ · بدهی ما: ۰ تومان',
        'شرکت نگین': 'طلب ما: ۰ · بدهی ما: ۳۲٬۰۰۰٬۰۰۰ تومان',
        'مریم محمدی': 'طلب ما: ۱۲٬۰۰۰٬۰۰۰ · بدهی ما: ۴٬۰۰۰٬۰۰۰ تومان'
    };
    const party = document.getElementById('party-choice');
    const method = document.getElementById('payment-method');
    let chequeComplete = false;
    party.addEventListener('input', () => {
        document.getElementById('party-balance').textContent = balances[party.value] || 'برای نمایش تراز، طرف‌حساب را انتخاب کنید.';
    });
    function updateMethod() {
        document.querySelectorAll('.method-section').forEach((section) => {
            const active = section.id === `method-${method.value}`;
            section.hidden = !active;
            section.querySelectorAll('input, button').forEach((control) => { control.disabled = !active; });
        });
        const direction = paymentForm.querySelector('[name="direction"]:checked').value;
        document.getElementById('card-direction').textContent = direction === 'receive'
            ? 'مبدأ: حساب طرف مقابل · مقصد: حساب کسب‌وکار'
            : 'مبدأ: حساب کسب‌وکار · مقصد: حساب طرف مقابل';
    }
    method.addEventListener('change', updateMethod);
    paymentForm.querySelectorAll('[name="direction"]').forEach((radio) => radio.addEventListener('change', updateMethod));
    updateMethod();
    document.getElementById('open-cheque').addEventListener('click', () => document.getElementById('cheque-form').showModal());
    document.getElementById('cheque-demo').addEventListener('submit', (event) => {
        event.preventDefault();
        chequeComplete = true;
        document.getElementById('cheque-status').textContent = 'اطلاعات چک تکمیل شد';
        document.getElementById('cheque-form').close();
    });
    paymentForm.addEventListener('submit', (event) => {
        event.preventDefault();
        if (method.value === 'cheque' && !chequeComplete) {
            showDemoMessage('ابتدا اطلاعات چک را تکمیل کنید.');
            return;
        }
        const direction = paymentForm.querySelector('[name="direction"]:checked').value;
        const amount = Number(document.getElementById('payment-amount').value).toLocaleString('fa-IR');
        if (method.value !== 'cheque') {
            const resource = document.querySelector(`#method-${method.value} input[list]`).value;
            const resourceKey = { 'صندوق فروشگاه': 'cash', 'بانک ملت': 'bank', 'بانک سامان': 'saman' }[resource];
            ledgerTable.dispatchEvent(new CustomEvent('demo-movement', { detail: {
                date: paymentForm.querySelector('input[type="date"]').value,
                resource, resourceKey, party: party.value,
                description: direction === 'receive' ? 'دریافت مستقل' : 'پرداخت مستقل',
                incoming: direction === 'receive' ? amount : '—',
                outgoing: direction === 'pay' ? amount : '—'
            } }));
        }
        paymentForm.closest('dialog').close();
        showDemoMessage(method.value === 'cheque'
            ? 'نمونه ثبت چک تکمیل شد؛ اثر بانکی هنگام وصول یا پاس‌شدن است. ثبت واقعی انجام نشده است.'
            : 'گردش نمونه به فهرست اضافه شد؛ ثبت واقعی موجودی و سند حسابداری انجام نشده است.');
    });
}
