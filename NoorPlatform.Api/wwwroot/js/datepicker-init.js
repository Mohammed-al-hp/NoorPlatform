/**
 * منصة نور — تقويم موحّد لكل حقول التاريخ والشهر والوقت (نفس تقويم صفحة الحضور):
 * ميلادي، واجهة عربية، وأرقام إنجليزية دائماً مهما كانت لغة المتصفح.
 * يفعَّل تلقائياً على الحقول الموجودة وعلى أي حقل يُضاف لاحقاً (النوافذ والصفحات الديناميكية).
 */
(function (global) {
    'use strict';

    const arabicLocale = {
        weekdays: {
            shorthand: ['أحد', 'اثنين', 'ثلاثاء', 'أربعاء', 'خميس', 'جمعة', 'سبت'],
            longhand: ['الأحد', 'الاثنين', 'الثلاثاء', 'الأربعاء', 'الخميس', 'الجمعة', 'السبت']
        },
        months: {
            shorthand: ['ينا', 'فبر', 'مار', 'أبر', 'ماي', 'يون', 'يول', 'أغس', 'سبت', 'أكت', 'نوف', 'ديس'],
            longhand: ['يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو', 'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر']
        },
        rangeSeparator: ' إلى ',
        weekAbbreviation: 'أسبوع',
        scrollTitle: 'مرر للتغيير',
        toggleTitle: 'اضغط للتبديل',
        amPM: ['ص', 'م'],
        firstDayOfWeek: 6, // السبت: بداية الأسبوع في ليبيا
        ordinal: () => ''
    };

    const SELECTOR = 'input[type="date"], input[type="month"], input[type="time"]';

    function optionsFor(input) {
        const common = {
            locale: arabicLocale,
            allowInput: true,
            disableMobile: true, // تقويم المنصة نفسه على الجوال بدل تقويم النظام (الذي قد يعرض أرقاماً هندية)
            minDate: input.min || null,
            maxDate: input.max || null
        };
        switch (input.type) {
            case 'month':
                return global.monthSelectPlugin
                    ? { ...common, altInput: true, plugins: [new global.monthSelectPlugin({ shorthand: false, dateFormat: 'Y-m', altFormat: 'F Y' })] }
                    : null; // الإضافة لم تُحمَّل: يبقى الحقل الأصلي
            case 'time':
                return { ...common, enableTime: true, noCalendar: true, dateFormat: 'H:i', time_24hr: true, minDate: null, maxDate: null };
            default:
                return { ...common, dateFormat: 'Y-m-d', altInput: true, altFormat: 'd/m/Y' };
        }
    }

    const nativeValue = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value');

    /**
     * كثير من الشاشات تكتب القيمة مباشرة (input.value = '2026-11-19') عند فتح نافذة تعديل.
     * مع حقل العرض البديل لا تظهر هذه القيمة للمستخدم، فنجعل التقويم يتبع أي كتابة على القيمة.
     */
    function followValueWrites(input) {
        Object.defineProperty(input, 'value', {
            configurable: true,
            get() { return nativeValue.get.call(this); },
            set(v) {
                nativeValue.set.call(this, v);
                const fp = this._flatpickr;
                if (!fp || input._fpSyncing) return;
                const current = fp.selectedDates[0] ? fp.formatDate(fp.selectedDates[0], fp.config.dateFormat) : '';
                if ((v || '') === current) return; // الكتابة صادرة من التقويم نفسه
                input._fpSyncing = true;
                try {
                    if (v) fp.setDate(v, false); else fp.clear(false);
                } finally {
                    input._fpSyncing = false;
                }
            }
        });
    }

    function initInput(input) {
        if (input.dataset.flatpickrInit === '1' || !global.flatpickr) return;
        const opts = optionsFor(input);
        if (!opts) return;
        input.dataset.flatpickrInit = '1';
        global.flatpickr(input, opts);
        followValueWrites(input);
    }

    function initDatePickers(root) {
        const scope = root || document;
        if (scope.matches?.(SELECTOR)) initInput(scope);
        scope.querySelectorAll?.(SELECTOR).forEach(initInput);
    }

    /** تحديث أقل/أكبر تاريخ مسموح لحقل مفعَّل أو غير مفعَّل. */
    function setRange(input, min, max) {
        if (!input) return;
        if (min !== undefined) input.min = min || '';
        if (max !== undefined) input.max = max || '';
        if (input._flatpickr) {
            if (min !== undefined) input._flatpickr.set('minDate', min || null);
            if (max !== undefined) input._flatpickr.set('maxDate', max || null);
        }
    }

    function start() {
        initDatePickers(document);
        // الحقول التي تُرسم لاحقاً (صفحة التقييم التربوي، النوافذ...) تأخذ التقويم نفسه تلقائياً
        new MutationObserver(mutations => {
            for (const m of mutations) {
                m.addedNodes.forEach(node => { if (node.nodeType === 1) initDatePickers(node); });
            }
        }).observe(document.body, { childList: true, subtree: true });
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();

    global.NoorDatePickers = { init: initDatePickers, setRange };
})(window);
