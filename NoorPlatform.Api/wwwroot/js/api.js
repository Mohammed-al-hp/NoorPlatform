/**
 * منصة نور — طبقة API ومعالجة الأخطاء
 */
(function (global) {
    'use strict';

    const app = () => global.NoorApp;
    const U = () => app().utils;

    const STATUS_MESSAGES = {
        400: 'البيانات المرسلة ناقصة أو غير صحيحة. راجع الحقول وأعد المحاولة',
        401: 'انتهت الجلسة، يرجى تسجيل الدخول مجدداً',
        403: 'عذراً، لا تملك صلاحية تنفيذ هذه العملية',
        404: 'العنصر المطلوب غير موجود أو تم حذفه',
        405: 'هذه العملية غير مدعومة في الخادم. حدّث الصفحة وأعد المحاولة',
        409: 'تتعارض هذه العملية مع بيانات موجودة مسبقاً',
        413: 'حجم الملف أو البيانات أكبر من الحد المسموح',
        415: 'نوع الملف أو البيانات غير مدعوم',
        429: 'طلبات كثيرة جداً. يرجى المحاولة بعد قليل',
        500: 'حدث خطأ داخلي في الخادم. حاول لاحقاً، وإن تكرر فأبلغ مسؤول النظام',
        502: 'الخادم غير متوفر حالياً. حاول لاحقاً',
        503: 'الخادم غير متوفر حالياً. حاول لاحقاً',
        504: 'تأخر الخادم في الرد. حاول لاحقاً'
    };

    /**
     * يحوّل أي خطأ (نصاً أو Error) إلى رسالة عربية تبيّن السبب. الرسائل العربية تمر كما هي،
     * والنص التقني الأصلي يُذكر في آخر الرسالة ليسهل تتبعه.
     */
    function arabicError(error, status) {
        const raw = String((typeof error === 'string' ? error : error?.message) || '').trim();
        if (/[\u0600-\u06FF]/.test(raw)) return raw;

        const code = status || error?.status || parseInt((raw.match(/^HTTP (\d{3})$/) || [])[1], 10) || 0;
        if (code) {
            const known = STATUS_MESSAGES[code] || (code >= 500 ? STATUS_MESSAGES[500] : 'رفض الخادم تنفيذ العملية');
            return `${known} (رمز الخطأ: ${code})`;
        }
        if (!raw) return 'حدث خطأ غير متوقع';
        if (/failed to fetch|networkerror|load failed|network request failed/i.test(raw)) {
            return 'لا يوجد اتصال بالإنترنت أو الخادم غير متاح';
        }

        const tech = ` (تفاصيل تقنية: ${raw.slice(0, 120)})`;
        if (/JSON/.test(raw)) return 'وصل من الخادم رد غير مفهوم. حدّث الصفحة وأعد المحاولة' + tech;
        if (/quota/i.test(raw)) return 'مساحة التخزين في المتصفح ممتلئة' + tech;
        const advice = 'قد تكون العملية نُفّذت فعلاً، فحدّث الصفحة وتحقق قبل إعادة المحاولة';
        if (/maximum call stack|too much recursion/i.test(raw)) {
            return 'خطأ برمجي في الصفحة: خطوة تكرر نفسها بلا نهاية فأوقفها المتصفح. ' + advice + tech;
        }
        if (/is not a function|is not defined|undefined|null|can't access|before initialization/i.test(raw)) {
            return 'خطأ برمجي في الصفحة: عنصر أو بيان ناقص. ' + advice + tech;
        }
        return 'حدث خطأ غير متوقع. ' + advice + tech;
    }

    function messageFromApiPayload(payload, status) {
        const isArabic = (v) => typeof v === 'string' && /[\u0600-\u06FF]/.test(v);
        if (isArabic(payload?.message)) return payload.message;
        const parts = Object.values(payload?.errors || {}).flat().filter(isArabic);
        if (parts.length) return parts.join(' — ');
        if (payload?.message || payload?.title) console.error('API ' + status, payload); // النص الإنجليزي للمطوّر فقط
        return arabicError('', status);
    }

    function handleApiError(error, options) {
        const opts = options || {};
        const status = error?.status;
        let message = arabicError(error);
        if (!status && error instanceof Error) console.error(error); // المسار الكامل للخطأ البرمجي في أدوات المطوّر

        if (status === 401) {
            message = 'انتهت الجلسة، يرجى تسجيل الدخول مجدداً';
            if (!opts.skipLogout) {
                // ─── إصلاح: توجيه المستخدم فوراً لصفحة تسجيل الدخول عند انتهاء الجلسة ───
                if (typeof global.logout === 'function') global.logout();
                else global.location.href = '/index.html';
            }
        } else if (status === 403) {
            // ─── إصلاح: رسالة واضحة عند رفض الوصول (403 Forbidden) ───
            message = arabicError(error, 403);
        } else if (status === 404) {
            message = arabicError(error, 404);
        }

        if (!opts.silent && !error?.mustChangePassword && app().ui?.showToast) {
            app().ui.showToast(message, 'error');
        }
        return message;
    }

    async function apiFetch(endpoint, method, body) {
        const state = app().state;
        if (!state.token) {
            const err = new Error('يرجى تسجيل الدخول');
            err.status = 401;
            throw err;
        }

        const options = {
            method: method || 'GET',
            headers: {
                Authorization: 'Bearer ' + state.token,
                'Content-Type': 'application/json'
            }
        };
        if (body && options.method !== 'GET') {
            options.body = JSON.stringify(body);
        }

        let res;
        try {
            res = await fetch(state.apiUrl + endpoint, options);
        } catch {
            const err = new Error('لا يوجد اتصال بالإنترنت أو الخادم غير متاح');
            err.status = 0;
            throw err;
        }

        if (res.status === 401 || res.headers.get('Token-Expired') === 'true') {
            const err = new Error('انتهت الجلسة، يرجى تسجيل الدخول مجدداً');
            err.status = 401;
            throw err;
        }

        // ─── إصلاح: التقاط كود 403 وعرض تنبيه واضح قبل رمي الخطأ ───
        if (res.status === 403) {
            const payload = await res.json().catch(() => ({}));
            const err = new Error(payload.message || 'عذراً، لا تملك صلاحية الوصول');
            err.status = 403;
            // الخادم يفرض تغيير كلمة المرور المؤقتة: افتح نافذة التغيير بدل عرض خطأ صلاحيات
            if (payload.code === 'MUST_CHANGE_PASSWORD') {
                err.mustChangePassword = true;
                global.NoorAccountMenu?.resetPasswordModal?.();
                app().ui?.openModal?.('changePasswordModal');
            }
            throw err;
        }

        if (!res.ok) {
            const payload = await res.json().catch(() => ({}));
            const err = new Error(messageFromApiPayload(payload, res.status));
            err.status = res.status;
            err.data = payload; // مثل 409 ARCHIVED_STUDENT_FOUND مع بيانات الطالب السابق
            throw err;
        }

        if (res.status === 204) return null;
        const text = await res.text();
        return text ? JSON.parse(text) : null;
    }

    async function apiFetchSafe(endpoint, method, body, options) {
        try {
            return await apiFetch(endpoint, method, body);
        } catch (e) {
            handleApiError(e, options);
            return null;
        }
    }

    async function apiFetchBlob(endpoint) {
        const state = app().state;
        if (!state.token) {
            const err = new Error('يرجى تسجيل الدخول');
            err.status = 401;
            throw err;
        }

        let res;
        try {
            res = await fetch(state.apiUrl + endpoint, {
                method: 'GET',
                headers: { Authorization: 'Bearer ' + state.token }
            });
        } catch {
            const err = new Error('لا يوجد اتصال بالإنترنت أو الخادم غير متاح');
            err.status = 0;
            throw err;
        }

        if (res.status === 401) {
            const err = new Error('انتهت الجلسة، يرجى تسجيل الدخول مجدداً');
            err.status = 401;
            throw err;
        }

        if (!res.ok) {
            const payload = await res.json().catch(() => ({}));
            const err = new Error(messageFromApiPayload(payload, res.status));
            err.status = res.status;
            throw err;
        }

        const blob = await res.blob();
        return URL.createObjectURL(blob);
    }

    async function openPdfInNewTab(endpoint, options) {
        const opts = options || {};
        try {
            const blobUrl = await apiFetchBlob(endpoint);
            window.open(blobUrl, '_blank');
        } catch (e) {
            handleApiError(e, opts);
        }
    }

    const api = { arabicError, apiFetch, apiFetchSafe, handleApiError, apiFetchBlob, openPdfInNewTab };
    app().api = api;

    global.arabicError = arabicError;
    global.apiFetch = apiFetch;
    global.handleApiError = handleApiError;
    global.openPdfInNewTab = openPdfInNewTab;
})(window);