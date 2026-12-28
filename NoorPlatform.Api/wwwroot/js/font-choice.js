/**
 * منصة نور — اختيار خط الواجهة (تجوال أو Cairo).
 * يُحمَّل في <head> قبل رسم الصفحة حتى لا يظهر الخط الآخر لحظة الفتح.
 * الاختيار شخصي ويُحفظ على الجهاز؛ خط النص القرآني لا يتغيّر.
 */
(function (global) {
    'use strict';

    const KEY = 'noor_font';
    const FONTS = { tajawal: 'تجوال', cairo: 'Cairo' };
    const root = document.documentElement;

    function get() {
        return root.dataset.font === 'cairo' ? 'cairo' : 'tajawal';
    }

    function apply(name) {
        root.dataset.font = FONTS[name] ? name : 'tajawal';
        document.querySelectorAll('input[name="noorFont"]').forEach(r => { r.checked = r.value === get(); });
    }

    function set(name) {
        apply(name);
        try { localStorage.setItem(KEY, get()); } catch { /* التخزين معطّل: يبقى الاختيار لهذه الزيارة */ }
    }

    /** اسم الخط الحالي للرسوم البيانية (Canvas لا يقرأ متغيرات CSS). */
    function family() {
        return get() === 'cairo' ? 'Cairo' : 'Tajawal';
    }

    let saved = null;
    try { saved = localStorage.getItem(KEY); } catch { /* لا شيء */ }
    apply(saved);
    document.addEventListener('DOMContentLoaded', () => apply(get()));
    // تغيير الخط في تبويب آخر ينعكس هنا
    global.addEventListener('storage', e => { if (e.key === KEY) apply(e.newValue); });

    global.NoorFont = { FONTS, get, set, family };
})(window);
