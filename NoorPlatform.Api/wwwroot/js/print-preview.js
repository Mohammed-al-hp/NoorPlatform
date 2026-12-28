/**
 * منصة نور — نافذة معاينة واحدة لكل المطبوعات.
 * المستند يُنشئه الخادم (PDF) ويُعرض هنا مع: طباعة، تصدير PDF، وتصدير Excel إن وُجد.
 */
(function (global) {
    'use strict';

    const $ = id => document.getElementById(id);
    const toast = (msg, type) => global.showToast && global.showToast(msg, type);
    let doc = null;      // وصف المستند المفتوح
    let blobUrl = null;  // رابط الملف المعروض
    let request = 0;     // يُهمل رد طلب قديم إذا تغيّر الخيار أثناء التحميل

    const canEmbedPdf = () => navigator.pdfViewerEnabled !== false;

    function setBusy(message, isError) {
        const state = $('printPreviewState');
        state.hidden = !message;
        state.textContent = message || '';
        state.classList.toggle('error', !!isError);
    }

    function release() {
        $('printPreviewFrame').removeAttribute('src');
        if (blobUrl) URL.revokeObjectURL(blobUrl);
        blobUrl = null;
    }

    function setReady(ready) {
        $('printPreviewPrint').disabled = !ready;
        $('printPreviewPdf').disabled = !ready;
    }

    function selection() {
        const value = $('printPreviewSelect').value;
        return { value, option: doc.options ? doc.options.items.find(o => String(o.value) === value) : null };
    }

    async function load() {
        const mine = ++request;
        release();
        setReady(false);
        $('printPreviewFrame').hidden = true;
        $('printPreviewOpen').hidden = true;
        setBusy('جاري تجهيز المستند...');
        try {
            const url = await global.NoorApp.api.apiFetchBlob(doc.pdf(selection().value));
            if (mine !== request) { URL.revokeObjectURL(url); return; }
            blobUrl = url;
            setReady(true);
            if (canEmbedPdf()) {
                setBusy('');
                $('printPreviewFrame').hidden = false;
                $('printPreviewFrame').src = url;
            } else {
                setBusy('المستند جاهز. هذا المتصفح لا يعرض ملفات PDF داخل الصفحة.');
                $('printPreviewOpen').hidden = false;
            }
        } catch (e) {
            if (mine !== request) return;
            setBusy(typeof global.arabicError === 'function' ? global.arabicError(e) : e.message, true);
            if (e.status === 401 && typeof global.logout === 'function') { close(); global.logout(); }
        }
    }

    /**
     * @param {object} options
     * title: عنوان النافذة، pdf(value): مسار ملف PDF، excel(value): مسار Excel (اختياري)،
     * fileName(option): اسم الملف دون امتداد، options: { label, items:[{value,label}], value } (اختياري)،
     * notice: تنبيه يظهر أعلى المعاينة (اختياري)
     */
    function open(options) {
        doc = options;
        $('printPreviewTitle').textContent = doc.title;
        const wrap = $('printPreviewOptions');
        const select = $('printPreviewSelect');
        wrap.hidden = !doc.options;
        select.replaceChildren();
        if (doc.options) {
            $('printPreviewOptionsLabel').textContent = doc.options.label;
            doc.options.items.forEach(o => select.add(new Option(o.label, o.value)));
            select.value = doc.options.value == null ? String(doc.options.items[0].value) : String(doc.options.value);
        }
        $('printPreviewExcel').hidden = !doc.excel;
        $('printPreviewNotice').hidden = !doc.notice;
        $('printPreviewNotice').textContent = doc.notice || '';
        global.openModal('printPreviewModal');
        load();
    }

    function close() {
        request++;
        global.closeModal('printPreviewModal');
        release();
    }

    function openInTab() {
        if (blobUrl && !global.open(blobUrl, '_blank')) toast('اسمح بالنوافذ المنبثقة لفتح المستند', 'warning');
    }

    function print() {
        if (!blobUrl) return;
        if (!canEmbedPdf()) { openInTab(); return; }
        try {
            const win = $('printPreviewFrame').contentWindow;
            win.focus();
            win.print();
        } catch {
            // بعض المتصفحات تمنع طباعة الإطار: يُفتح المستند في تبويب ليُطبع منه
            openInTab();
        }
    }

    function save(url, name) {
        const a = document.createElement('a');
        a.href = url;
        a.download = name;
        document.body.appendChild(a);
        a.click();
        a.remove();
    }

    const fileName = () => doc.fileName(selection().option).replace(/[\\/:*?"<>|\s]+/g, '_');

    function downloadPdf() {
        if (blobUrl) save(blobUrl, fileName() + '.pdf');
    }

    async function downloadExcel() {
        const btn = $('printPreviewExcel');
        btn.disabled = true;
        try { await excel(doc.excel(selection().value), fileName()); }
        finally { btn.disabled = false; }
    }

    async function excel(endpoint, name) {
        try {
            const url = await global.NoorApp.api.apiFetchBlob(endpoint);
            save(url, name + '.xlsx');
            setTimeout(() => URL.revokeObjectURL(url), 10000);
            toast('تم تصدير ملف Excel', 'success');
        } catch (e) {
            global.NoorApp.api.handleApiError(e);
        }
    }

    // ─── المستندات ───
    const circleQuery = id => (id ? '?circleId=' + encodeURIComponent(id) : '');

    function registrationForm() {
        open({
            title: 'استمارة تسجيل طالب',
            pdf: () => '/reports/registration-form',
            fileName: () => 'استمارة تسجيل طالب'
        });
    }

    async function studentsList() {
        let circles = global.NoorApp.state.circles || [];
        if (!circles.length) {
            try { circles = await global.apiFetch('/circles?extrasOnly=false') || []; } catch { circles = []; }
        }
        open({
            title: 'كشف بيانات الطلاب',
            options: {
                label: 'الحلقة',
                items: [{ value: '', label: 'كل الحلقات' }].concat(
                    circles.filter(c => !c.isExtra).map(c => ({ value: c.id, label: c.name })))
            },
            pdf: id => '/reports/students-list/pdf' + circleQuery(id),
            excel: id => '/reports/students-list/excel' + circleQuery(id),
            fileName: o => 'كشف الطلاب' + (o && o.value ? ' ' + o.label : '')
        });
    }

    function studentReport(id) {
        open({ title: 'التقرير الشهري للطالب', pdf: () => `/reports/monthly/${id}`, fileName: () => `تقرير طالب ${id}` });
    }

    function certificate(id) {
        open({ title: 'شهادة تقدير', pdf: () => `/reports/certificate/${id}`, fileName: () => `شهادة ${id}` });
    }

    global.NoorPrint = {
        open, close, load, print, openInTab, downloadPdf, downloadExcel, excel,
        registrationForm, studentsList, studentReport, certificate
    };
})(window);
