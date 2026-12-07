/**
 * منصة نور — الرسائل وطلبات الإذن
 * الأسرة (ولي الأمر أو الطالب): تراسل المحفّظ أو الإدارة، وتطلب إذناً ليوم محدد، وترد داخل أي محادثة.
 * المحفّظ/الإدارة: يبدأ رسالة لولي أمر، يرد داخل المحادثة، ويوافق على طلب الإذن أو يرفضه.
 * محادثات الفريق: المحفّظ يراسل الإدارة، والإدارة تراسل أي محفّظ.
 */
(function (global) {
    'use strict';

    const app = () => global.NoorApp;
    const apiFetch = (e, m, b) => app().api.apiFetch(e, m, b);
    const utils = () => (typeof global.getNoorUtils === 'function' ? global.getNoorUtils() : (global.NoorUtils || app().utils));
    const esc = (s) => utils().escapeHtml(s);
    const ic = (n, s) => (window.Icon ? window.Icon(n, { size: s || 12 }) : '');

    const LEAVE_STATUS = {
        Pending: { label: 'بانتظار الرد', cls: 'leave-pending', icon: 'clock' },
        Approved: { label: 'تمت الموافقة', cls: 'leave-approved', icon: 'check-circle' },
        Rejected: { label: 'لم تتم الموافقة', cls: 'leave-rejected', icon: 'x-circle' }
    };

    let threads = [];
    let filter = 'all';
    let composeKind = 'General';

    /** ولي الأمر والطالب يستخدمان صفحة الأسرة نفسها. */
    function isFamily() {
        const role = app().state.user?.role;
        return role === 'Parent' || role === 'Student';
    }
    function isStudent() {
        return app().state.user?.role === 'Student';
    }

    function libyaToday() {
        return new Date(Date.now() + 2 * 3600 * 1000).toISOString().slice(0, 10);
    }
    function addDays(ymd, days) {
        const d = new Date(ymd + 'T12:00:00Z');
        d.setUTCDate(d.getUTCDate() + days);
        return d.toISOString().slice(0, 10);
    }
    function dayLabel(value) {
        if (!value) return '';
        const ymd = String(value).slice(0, 10);
        const today = libyaToday();
        if (ymd === today) return 'اليوم';
        if (ymd === addDays(today, 1)) return 'غداً';
        if (ymd === addDays(today, -1)) return 'أمس';
        return utils().formatDateEnGb(ymd);
    }

    async function fetchMessages() {
        const list = document.getElementById('messagesList');
        if (!list) return;
        const family = isFamily();

        const btnNew = document.getElementById('btnNewMessage');
        if (btnNew) {
            btnNew.style.display = 'inline-flex';
            btnNew.innerHTML = ic('send', 14) + ' رسالة جديدة';
        }
        const btnLeave = document.getElementById('btnLeaveRequest');
        if (btnLeave) btnLeave.style.display = family ? 'inline-flex' : 'none';
        const subtitle = document.getElementById('messagesSubtitle');
        if (subtitle) {
            subtitle.textContent = family
                ? (isStudent() ? 'راسل محفّظك أو الإدارة، أو اطلب إذناً بالغياب' : 'راسل محفّظ ابنك أو الإدارة، أو اطلب إذناً بالغياب')
                : (app().state.user?.role === 'Admin'
                    ? 'رسائل أولياء الأمور والطلاب والمحفّظين وطلبات الإذن'
                    : 'رسائل أولياء الأمور والطلاب والإدارة وطلبات الإذن');
        }

        list.innerHTML = '<div class="msg-empty"><span class="spin-icon">' + ic('loader', 14) + '</span> جاري التحميل...</div>';

        try {
            threads = (await apiFetch(family ? '/messages/threads' : '/messages/inbox')) || [];
            render();
            // فتح الصفحة يعني قراءة ما وصل للأسرة
            if (family && threads.some(t => t.hasUnread)) {
                apiFetch('/messages/threads/read', 'POST').catch(() => { });
            }
        } catch (e) {
            list.innerHTML = '<div class="msg-empty msg-error">تعذر تحميل الرسائل</div>';
        }
        refreshLeaveBadge();
    }

    function render() {
        const list = document.getElementById('messagesList');
        if (!list) return;
        const family = isFamily();

        const filterBar = document.getElementById('msgFilter');
        const pendingLeaves = threads.filter(t => t.kind === 'LeaveRequest' && t.leaveStatus === 'Pending').length;
        if (filterBar) filterBar.hidden = family || !threads.length;
        const countEl = document.getElementById('msgLeaveCount');
        if (countEl) countEl.textContent = pendingLeaves ? pendingLeaves : '';

        const shown = threads.filter(t =>
            filter === 'leave' ? t.kind === 'LeaveRequest'
                : filter === 'unread' ? (family ? t.hasUnread : t.isRead === false)
                    : true);

        if (!shown.length) {
            list.innerHTML = threads.length
                ? '<div class="msg-empty">لا توجد رسائل في هذا التصنيف</div>'
                : `<div class="empty-state">
                       <div class="empty-state-icon">${ic('message-circle', 40)}</div>
                       <div class="empty-state-title">لا توجد رسائل بعد</div>
                       <p class="empty-state-desc">${family
                    ? 'تحتاج إذناً لغياب أو لديك سؤال؟ اضغط «طلب إذن» أو «رسالة جديدة».'
                    : 'ستظهر هنا رسائل أولياء الأمور والطلاب وطلبات الإذن، ومحادثاتك مع ' + (app().state.user?.role === 'Admin' ? 'المحفّظين.' : 'الإدارة.')}</p>
                   </div>`;
            return;
        }
        list.innerHTML = shown.map(renderThread).join('');
    }

    function setFilter(value, el) {
        filter = value;
        document.querySelectorAll('#msgFilter .filter-chip').forEach(c => c.classList.toggle('active', c === el));
        render();
    }

    function leaveBanner(m, family) {
        if (m.kind !== 'LeaveRequest') return '';
        const st = LEAVE_STATUS[m.leaveStatus] || LEAVE_STATUS.Pending;
        const who = m.studentName ? esc(m.studentName) : '';
        const canDecide = !family && m.leaveStatus === 'Pending';
        const ymd = m.leaveDate ? String(m.leaveDate).slice(0, 10) : '';
        const relative = dayLabel(ymd);
        const exact = ymd ? utils().formatDateEnGb(ymd) : '';
        const when = relative === exact ? exact : `${relative} (${exact})`;
        return `
            <div class="leave-banner ${st.cls}">
                <div class="leave-banner-main">
                    <span class="leave-banner-icon">${ic('calendar', 18)}</span>
                    <div>
                        <strong>طلب إذن${who ? ' — ' + who : ''}</strong>
                        <span>${esc(when)}</span>
                    </div>
                    <span class="leave-status">${ic(st.icon, 13)} ${st.label}</span>
                </div>
                ${canDecide ? `
                <div class="leave-actions">
                    <button class="btn btn-primary" onclick="NoorMessages.decideLeave(${Number(m.id)}, true, this)">${ic('check', 14)} موافقة</button>
                    <button class="btn btn-outline btn-danger-outline" onclick="NoorMessages.decideLeave(${Number(m.id)}, false, this)">${ic('x', 14)} رفض</button>
                    <span class="leave-actions-hint">الموافقة تسجّل الطالب «غائب بإذن» في ذلك اليوم تلقائياً</span>
                </div>` : ''}
            </div>`;
    }

    function roleTag(role) {
        if (role === 'Student') return '<span class="msg-role-tag">طالب</span>';
        if (role === 'Parent') return '<span class="msg-role-tag">ولي أمر</span>';
        if (role === 'Teacher') return '<span class="msg-role-tag msg-role-staff">محفّظ</span>';
        if (role === 'Admin') return '<span class="msg-role-tag msg-role-staff">الإدارة</span>';
        return '';
    }

    function renderThread(m) {
        const id = Number(m.id);
        const family = isFamily();
        const outgoing = m.direction === 'out';
        const counterpart = m.counterpartName || m.recipientName || m.senderName || '';
        const unread = family ? !!m.hasUnread : m.isRead === false;
        const header = (outgoing ? 'إلى: ' : 'من: ') + esc(counterpart) + (family ? '' : ' ' + roleTag(m.counterpartRole || m.senderRole));
        return `
            <div class="msg-thread${unread ? ' msg-thread-unread' : ''}${m.kind === 'LeaveRequest' ? ' msg-thread-leave' : ''}" data-msg-id="${id}">
                <div class="msg-thread-head">
                    <strong>${header}</strong>
                    <span>${utils().formatDateTimeEnGb(m.createdAt)}</span>
                </div>
                ${leaveBanner(m, family)}
                <p class="msg-thread-body">${esc(m.content)}</p>
                ${renderReplies(m.replies, family)}
                <div class="msg-thread-actions">
                    ${!family && unread ? `<button class="btn btn-outline" onclick="NoorMessages.markAsRead(${id})">${ic('check')} تعليم كمقروءة</button>` : ''}
                    <button class="btn btn-outline" onclick="NoorMessages.toggleReply(${id})">${ic('message-circle')} رد</button>
                </div>
                <div id="replyBox-${id}" class="msg-reply-box" style="display:none">
                    <textarea class="form-input" rows="2" maxlength="2000" placeholder="اكتب ردك..."></textarea>
                    <button class="btn btn-primary" onclick="NoorMessages.sendReply(${id}, this)">${ic('send')} إرسال الرد</button>
                </div>
            </div>`;
    }

    function renderReplies(replies, family) {
        if (!Array.isArray(replies) || !replies.length) return '';
        return replies.map(r => {
            // «رد مني» يُميَّز بلون مختلف ليسهل تتبع المحادثة
            const mine = family ? !!r.isMine : r.fromParent === false;
            return `
            <div class="msg-reply${mine ? ' msg-reply-mine' : ''}">
                <div class="msg-reply-head">
                    <strong>${esc(r.senderName)}</strong>
                    <span>${utils().formatDateTimeEnGb(r.createdAt)}</span>
                </div>
                <p>${esc(r.content)}</p>
            </div>`;
        }).join('');
    }

    function toggleReply(id) {
        const box = document.getElementById('replyBox-' + id);
        if (!box) return;
        box.style.display = box.style.display === 'none' ? 'block' : 'none';
        if (box.style.display === 'block') box.querySelector('textarea')?.focus();
    }

    async function sendReply(id, btn) {
        const box = document.getElementById('replyBox-' + id);
        const content = box?.querySelector('textarea')?.value?.trim();
        if (!content) {
            app().ui.showToast('اكتب نص الرد أولاً', 'error');
            return;
        }
        try {
            if (global.setBtnLoading) global.setBtnLoading(btn, true);
            const endpoint = isFamily() ? `/messages/${id}/parent-reply` : `/messages/${id}/reply`;
            await apiFetch(endpoint, 'POST', { content });
            app().ui.showToast('تم إرسال الرد', 'success');
            fetchMessages();
        } catch (e) {
            app().api.handleApiError(e);
        } finally {
            if (global.setBtnLoading) global.setBtnLoading(btn, false);
        }
    }

    async function markAsRead(id) {
        try {
            await apiFetch(`/messages/${id}/read`, 'PATCH');
            fetchMessages();
        } catch (e) {
            app().api.handleApiError(e);
        }
    }

    async function decideLeave(id, approve, btn) {
        let note = '';
        if (!approve) {
            note = prompt('سبب عدم الموافقة (اختياري — يصل للمرسل):') ?? null;
            if (note === null) return; // ألغى المحفّظ
        }
        try {
            if (global.setBtnLoading) global.setBtnLoading(btn, true);
            const res = await apiFetch(`/messages/${id}/leave-decision`, 'POST', { approve, note: note || null });
            app().ui.showToast(res?.message || 'تم', 'success');
            fetchMessages();
        } catch (e) {
            app().api.handleApiError(e);
        } finally {
            if (global.setBtnLoading) global.setBtnLoading(btn, false);
        }
    }

    /** شارة «طلبات إذن تنتظر ردك» في القائمة الجانبية للمحفّظ والإدارة. */
    async function refreshLeaveBadge() {
        const badge = document.getElementById('leaveRequestsBadge');
        if (!badge || isFamily()) return;
        try {
            const { count } = await apiFetch('/messages/pending-leaves/count');
            badge.textContent = count;
            badge.style.display = count > 0 ? 'inline-flex' : 'none';
        } catch (e) { /* شارة مساعدة فقط */ }
    }

    // ─── نافذة رسالة جديدة / طلب إذن ───

    function setKind(kind) {
        composeKind = kind === 'LeaveRequest' ? 'LeaveRequest' : 'General';
        const leave = composeKind === 'LeaveRequest';
        document.querySelectorAll('#msgKindSwitch [data-msg-kind]').forEach(b =>
            b.classList.toggle('active', b.dataset.msgKind === composeKind));
        const fields = document.getElementById('msgLeaveFields');
        if (fields) fields.hidden = !leave;
        const title = document.getElementById('newMessageTitle');
        if (title) title.innerHTML = ic(leave ? 'calendar' : 'mail', 18) + (leave ? ' طلب إذن' : ' رسالة جديدة');
        const label = document.getElementById('msgContentLabel');
        if (label) label.textContent = leave ? 'سبب الإذن' : 'نص الرسالة';
        const content = document.getElementById('msgContent');
        if (content) content.placeholder = leave ? 'مثال: موعد عند الطبيب، سفر عائلي...' : 'اكتب رسالتك هنا...';
        const send = document.querySelector('#newMessageModal .modal-footer .btn-primary');
        if (send) send.innerHTML = ic('send', 14) + (leave ? ' إرسال الطلب' : ' إرسال');
    }

    function setLeaveDate(ymd) {
        const el = document.getElementById('msgLeaveDate');
        if (!el) return;
        if (el._flatpickr) el._flatpickr.setDate(ymd, false); else el.value = ymd;
        document.querySelectorAll('#msgLeaveQuick [data-days]').forEach(b =>
            b.classList.toggle('active', addDays(libyaToday(), Number(b.dataset.days)) === ymd));
    }

    async function openNewMessageModal(kind) {
        const family = isFamily();
        const sel = document.getElementById('msgRecipientSelect');
        const kindSwitch = document.getElementById('msgKindSwitch');
        if (kindSwitch) kindSwitch.hidden = !family;

        if (sel) {
            if (family) {
                sel.innerHTML = '<option value="Admin|">إدارة المركز</option>';
                try {
                    const opts = await apiFetch('/messages/compose-options');
                    const teachers = opts?.teachers || [];
                    // المحفّظ أولاً: هو من يقرر الإذن عادة
                    sel.innerHTML = teachers.map(t => `<option value="Teacher|${Number(t.id)}">المحفّظ: ${esc(t.fullName)}</option>`).join('')
                        + '<option value="Admin|">إدارة المركز</option>';
                    const studentSel = document.getElementById('msgStudentSelect');
                    const studentGroup = document.getElementById('msgStudentGroup');
                    const students = opts?.students || [];
                    if (studentSel) studentSel.innerHTML = students.map(s => `<option value="${Number(s.id)}">${esc(s.fullName)}</option>`).join('');
                    // الطالب يطلب لنفسه، وولي الأمر لابن واحد لا يحتاج للاختيار
                    if (studentGroup) studentGroup.hidden = students.length <= 1;
                    const dateEl = document.getElementById('msgLeaveDate');
                    if (dateEl && opts) global.NoorDatePickers?.setRange(dateEl, opts.leaveMinDate, opts.leaveMaxDate);
                } catch (e) { /* يبقى خيار الإدارة متاحًا على الأقل */ }
            } else {
                const isAdmin = app().state.user?.role === 'Admin';
                // الإدارة: المحفّظون ثم أولياء الأمور. المحفّظ: الإدارة ثم أولياء أمور طلابه.
                let staffPart = isAdmin ? '' : '<optgroup label="الفريق"><option value="ToAdmin|">إدارة المركز</option></optgroup>';
                let parentPart = '';
                const [teachers, parents] = await Promise.all([
                    isAdmin ? apiFetch('/messages/teacher-recipients').catch(() => null) : Promise.resolve([]),
                    apiFetch('/messages/parent-recipients').catch(() => null)
                ]);
                if (isAdmin && teachers && teachers.length) {
                    staffPart = '<optgroup label="المحفّظون">' + teachers.map(t =>
                        `<option value="ToTeacher|${Number(t.userId)}">المحفّظ: ${esc(t.fullName)}</option>`).join('') + '</optgroup>';
                }
                if (parents && parents.length) {
                    parentPart = '<optgroup label="أولياء الأمور">' + parents.map(p => {
                        const kids = (p.children || []).join('، ');
                        return `<option value="Parent|${Number(p.userId)}">${esc(p.fullName)}${kids ? ' — ولي أمر: ' + esc(kids) : ''}</option>`;
                    }).join('') + '</optgroup>';
                }
                sel.innerHTML = '<option value="">— اختر المستلم —</option>' + staffPart + parentPart;
                if (!staffPart && !parentPart) sel.innerHTML = '<option value="">لا يوجد مستلمون متاحون</option>';
            }
        }
        document.getElementById('msgContent').value = '';
        setKind(family && kind === 'LeaveRequest' ? 'LeaveRequest' : 'General');
        setLeaveDate(addDays(libyaToday(), 1));
        app().ui.openModal('newMessageModal');
    }

    async function sendNewMessage() {
        const sel = document.getElementById('msgRecipientSelect');
        const content = document.getElementById('msgContent')?.value?.trim();
        const leave = isFamily() && composeKind === 'LeaveRequest';

        const [recipientType, recipientId] = (sel?.value || '').split('|');
        if (!recipientType) {
            app().ui.showToast('اختر المستلم', 'error');
            return;
        }
        if (!content) {
            app().ui.showToast(leave ? 'اكتب سبب الإذن' : 'نص الرسالة مطلوب', 'error');
            return;
        }
        const leaveDate = document.getElementById('msgLeaveDate')?.value;
        if (leave && !leaveDate) {
            app().ui.showToast('حدد يوم الإذن', 'error');
            return;
        }

        const btn = document.querySelector('#newMessageModal .modal-footer .btn-primary');
        try {
            if (global.setBtnLoading) global.setBtnLoading(btn, true);
            let res;
            if (recipientType === 'Parent') {
                res = await apiFetch('/messages/to-parent', 'POST', { parentUserId: parseInt(recipientId, 10), content });
            } else if (recipientType === 'ToAdmin') {
                res = await apiFetch('/messages/to-admin', 'POST', { content });
            } else if (recipientType === 'ToTeacher') {
                res = await apiFetch('/messages/to-teacher', 'POST', { teacherUserId: parseInt(recipientId, 10), content });
            } else {
                const studentId = parseInt(document.getElementById('msgStudentSelect')?.value, 10);
                res = await apiFetch('/messages', 'POST', {
                    recipientType,
                    recipientTeacherId: recipientId ? parseInt(recipientId, 10) : null,
                    content,
                    kind: leave ? 'LeaveRequest' : 'General',
                    studentId: leave && studentId ? studentId : null,
                    leaveDate: leave ? leaveDate : null
                });
            }
            app().ui.closeModal('newMessageModal');
            app().ui.showToast(res?.message || 'تم الإرسال', 'success');
            fetchMessages();
        } catch (e) {
            app().api.handleApiError(e);
        } finally {
            if (global.setBtnLoading) global.setBtnLoading(btn, false);
        }
    }

    document.getElementById('msgLeaveQuick')?.addEventListener('click', e => {
        const b = e.target.closest('[data-days]');
        if (b) setLeaveDate(addDays(libyaToday(), Number(b.dataset.days)));
    });
    document.getElementById('msgLeaveDate')?.addEventListener('change', e => setLeaveDate(e.target.value));

    async function openChildDetails(studentId, fullName) {
        document.getElementById('childDetailsTitle').innerHTML = (window.Icon ? window.Icon('clipboard-list', {size:16}) : '') + ' تفاصيل: ' + fullName;
        app().ui.openModal('childDetailsModal');

        const attList = document.getElementById('childAttendanceList');
        const hifzList = document.getElementById('childHifzList');
        attList.innerHTML = '<div style="text-align:center;padding:20px;color:var(--text-muted)"><span class="spin-icon">' + (window.Icon ? window.Icon('loader', {size:14}) : '') + '</span> جاري التحميل...</div>';
        hifzList.innerHTML = '<div style="text-align:center;padding:20px;color:var(--text-muted)"><span class="spin-icon">' + (window.Icon ? window.Icon('loader', {size:14}) : '') + '</span> جاري التحميل...</div>';

        try {
            const records = await apiFetch(`/attendance/student/${studentId}`);
            if (!records.length) {
                attList.innerHTML = '<p style="text-align:center;padding:16px;color:var(--text-muted);font-size:13px">لا توجد سجلات حضور بعد</p>';
            } else {
                const ic = (n, s) => window.Icon ? window.Icon(n, {size: s || 12}) : '';
            const statusLabels = {
                Present: ic('check-circle') + ' حاضر',
                Late: ic('clock') + ' متأخر',
                ExcusedAbsence: ic('file-text') + ' غائب بإذن',
                UnexcusedAbsence: ic('x-circle') + ' غائب بدون إذن'
            };
                attList.innerHTML = records.map(r => `
                <div style="display:flex;justify-content:space-between;padding:8px 4px;border-bottom:1px solid var(--border);font-size:13px">
                    <span>${utils().formatDateEnGb(r.date)}</span>
                    <span>${statusLabels[r.status] || r.status}</span>
                </div>`).join('');
            }
        } catch (e) {
            attList.innerHTML = '<p style="text-align:center;padding:16px;color:#ef4444;font-size:13px">تعذر تحميل سجل الحضور</p>';
        }

        try {
            const records = await apiFetch(`/hifz/student/${studentId}`);
            if (!records.length) {
                hifzList.innerHTML = '<p style="text-align:center;padding:16px;color:var(--text-muted);font-size:13px">لا توجد سجلات تسميع بعد</p>';
            } else {
                hifzList.innerHTML = records.map(r => {
                    const typeLabel = r.type === 'Memorization' ? 'حفظ جديد' : 'مراجعة';
                    return `<div style="padding:10px 4px;border-bottom:1px solid var(--border);font-size:13px">
                    <div style="display:flex;justify-content:space-between;margin-bottom:2px">
                        <strong>${esc(r.surahName || '')} (${esc(r.verses || '')})</strong>
                        <span style="color:var(--text-muted);font-size:11px">${utils().formatDateEnGb(r.date)}</span>
                    </div>
                    <div style="color:var(--text-muted)">${typeLabel} — ${esc(r.evaluation || '—')}</div>
                </div>`;
                }).join('');
            }
        } catch (e) {
            hifzList.innerHTML = '<p style="text-align:center;padding:16px;color:#ef4444;font-size:13px">تعذر تحميل سجل التسميع</p>';
        }
    }
    global.NoorMessages = { fetchMessages, markAsRead, toggleReply, sendReply, openNewMessageModal, sendNewMessage, openChildDetails, setFilter, setKind, decideLeave, refreshLeaveBadge };
    global.openNewMessageModal = () => openNewMessageModal('General');
    global.sendNewMessage = sendNewMessage;
})(window);
