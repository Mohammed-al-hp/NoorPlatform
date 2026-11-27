/**
 * منصة نور — التحفيز: نجم الحلقة الشهري، ترتيب الطالب في حلقته، وبطاقة «اليوم».
 * المحفّظ/الإدارة: بطاقة لكل حلقة (متصدر هذا الشهر + نجم الشهر الماضي وتسجيل مكافأته).
 * الطالب: ماذا حدث اليوم، كم نقطة، ما الدرس القادم، وترتيبه هذا الشهر.
 * ولي الأمر: بطاقة «اليوم» لكل ابن.
 */
(function (global) {
    'use strict';

    const app = () => global.NoorApp;
    const apiFetch = (e, m, b) => app().api.apiFetch(e, m, b);
    const esc = (s) => (global.escapeHtml ? global.escapeHtml(s) : String(s ?? ''));
    const ic = (n, s) => (global.Icon ? global.Icon(n, { size: s || 14 }) : '');

    const ATTENDANCE_LOOK = {
        Present: { cls: 'is-present', icon: 'check-circle' },
        Late: { cls: 'is-late', icon: 'clock' },
        ExcusedAbsence: { cls: 'is-excused', icon: 'file-text' },
        UnexcusedAbsence: { cls: 'is-absent', icon: 'x-circle' }
    };

    const role = () => app()?.state?.user?.role;
    const firstName = (name) => String(name || '').trim().split(/\s+/)[0] || '';
    const initial = (name) => esc(String(name || '').trim().charAt(0));
    const medal = (rank) => rank === 1 ? '🥇' : rank === 2 ? '🥈' : rank === 3 ? '🥉' : `<span class="rank-num">${rank}</span>`;

    // ═══════════════════════ المحفّظ والإدارة ═══════════════════════

    let pendingAward = null;
    /** من يمكن تكريمه في البطاقات المعروضة: المفتاح «حلقة:طالب». */
    const awardTargets = new Map();

    async function loadStaffStars() {
        const panel = document.getElementById('circleStarsPanel');
        if (!panel) return;
        if (role() !== 'Teacher' && role() !== 'Admin') { panel.hidden = true; return; }
        try {
            const circles = await apiFetch('/circle-stars');
            if (!circles?.length) { panel.hidden = true; return; }
            awardTargets.clear();
            panel.hidden = false;
            panel.innerHTML = `
                <div class="star-panel-head">
                    <h3>${ic('award', 18)} نجوم الحلقات</h3>
                    <span>${esc(circles[0].currentMonth.monthLabel)}</span>
                </div>
                <div class="star-cards">${circles.map(renderCircleCard).join('')}</div>`;
        } catch (e) {
            panel.hidden = true;
        }
    }

    function renderCircleCard(c) {
        const cur = c.currentMonth;
        const prev = c.previousMonth;
        const leaders = (cur.ranking || []).filter(r => r.points > 0);
        const prevStar = (prev.stars || [])[0];
        const awarded = prev.award;

        const leaderItem = r => `
                    <li>
                        <span class="star-rank">${medal(r.rank)}</span>
                        <span class="star-name" title="${esc(r.fullName)}">${esc(r.fullName)}</span>
                        <span class="star-points">${r.points} <small>نقطة</small></span>
                    </li>`;
        const leaderList = leaders.length
            ? `<ol class="star-ranking">${leaders.slice(0, VISIBLE).map(leaderItem).join('')}</ol>
               ${moreBlock(leaders.slice(VISIBLE), list => `<ol class="star-ranking">${list.map(leaderItem).join('')}</ol>`)}`
            : `<p class="star-empty">لم تُسجَّل نقاط هذا الشهر بعد — أول تسميع يصنع المتصدر!</p>`;

        let previousBlock;
        if (!prevStar) {
            previousBlock = `<p class="star-prev-empty">لا يوجد نجم للأسبوع الماضي</p>`;
        } else if (awarded) {
            const awardedName = (prev.stars || []).find(s => s.studentId === awarded.studentId)?.fullName || prevStar.fullName;
            previousBlock = `
                <div class="star-prev is-awarded">
                    <span class="star-prev-badge">★</span>
                    <div><strong>${esc(awardedName)}</strong><span>كُرّم بـ: ${esc(awarded.reward)}</span></div>
                    <span class="star-prev-done">${ic('check-circle', 14)} سُلّمت</span>
                </div>`;
        } else {
            const stars = prev.stars || [];
            const tie = stars.length > 1;
            const tile = s => {
                const key = `${Number(c.circleId)}:${Number(s.studentId)}`;
                awardTargets.set(key, {
                    circleId: Number(c.circleId),
                    studentId: Number(s.studentId),
                    monthStart: prev.monthStart,
                    fullName: s.fullName,
                    meta: `${c.circleName} — ${s.points} نقطة (${prev.monthLabel})`
                });
                return `
                <div class="star-prev">
                    <span class="star-prev-badge">★</span>
                    <div><strong title="${esc(s.fullName)}">${esc(s.fullName)}</strong><span>${s.points} نقطة</span></div>
                    <button type="button" class="btn btn-gold btn-sm" onclick="NoorEngagement.openAward('${key}')">${ic('award', 13)} تكريم</button>
                </div>`;
            };
            const tieNote = tie
                ? `<p class="star-tie-note">${ic('users', 13)} تعادل ${stars.length} طلاب بـ ${stars[0].points} نقطة — اختر من تكرّمه</p>`
                : '';
            previousBlock = `${tieNote}
                <div class="star-prev-grid">${stars.slice(0, VISIBLE).map(tile).join('')}</div>
                ${moreBlock(stars.slice(VISIBLE), list => `<div class="star-prev-grid">${list.map(tile).join('')}</div>`)}`;
        }

        return `
            <article class="star-card">
                <header>
                    <strong>${esc(c.circleName)}</strong>
                    <span>${c.studentCount} طالب</span>
                </header>
                <div class="star-card-body">
                    <div class="star-card-section">
                        <h4>متصدرو هذا الشهر</h4>
                        ${leaderList}
                    </div>
                    <div class="star-card-section star-card-prev">
                        <h4>نجم الشهر الماضي <small>${esc(prev.monthLabel)}</small></h4>
                        ${previousBlock}
                    </div>
                </div>
            </article>`;
    }

    /** عدد العناصر الظاهرة في كل قائمة قبل زر «عرض الكل». */
    const VISIBLE = 5;

    /** بقية القائمة مطوية خلف «عرض الكل» حتى لا تطول البطاقة عند التعادل أو كثرة الطلاب. */
    function moreBlock(rest, render) {
        if (!rest.length) return '';
        return `<details class="star-more">
                    <summary>عرض الكل (+${rest.length})</summary>
                    ${render(rest)}
                </details>`;
    }

    function openAward(key) {
        const target = awardTargets.get(key);
        if (!target) return;
        pendingAward = { circleId: target.circleId, studentId: target.studentId, monthStart: target.monthStart };
        const nameEl = document.getElementById('awardStudentName');
        const metaEl = document.getElementById('awardStudentMeta');
        if (nameEl) nameEl.textContent = target.fullName;
        if (metaEl) metaEl.textContent = target.meta;
        const input = document.getElementById('awardReward');
        if (input) input.value = '';
        document.querySelectorAll('#awardQuick button').forEach(b => b.classList.remove('active'));
        app().ui.openModal('circleStarAwardModal');
    }

    async function saveAward() {
        if (!pendingAward) return;
        const reward = document.getElementById('awardReward')?.value?.trim();
        if (!reward) {
            app().ui.showToast('اختر المكافأة أو اكتبها', 'error');
            return;
        }
        const btn = document.getElementById('btnSaveAward');
        try {
            if (global.setBtnLoading) global.setBtnLoading(btn, true);
            const res = await apiFetch('/circle-stars/award', 'POST', { ...pendingAward, reward });
            app().ui.closeModal('circleStarAwardModal');
            app().ui.showToast(res?.message || 'تم تسجيل التكريم', 'success');
            pendingAward = null;
            loadStaffStars();
        } catch (e) {
            app().api.handleApiError(e);
        } finally {
            if (global.setBtnLoading) global.setBtnLoading(btn, false);
        }
    }

    document.getElementById('awardQuick')?.addEventListener('click', e => {
        const b = e.target.closest('button');
        if (!b) return;
        document.querySelectorAll('#awardQuick button').forEach(x => x.classList.toggle('active', x === b));
        const input = document.getElementById('awardReward');
        if (input) input.value = b.textContent.trim();
    });

    // ═══════════════════════ بطاقة «اليوم» ═══════════════════════

    function renderToday(t, { compact } = {}) {
        const att = t.attendance ? ATTENDANCE_LOOK[t.attendance.status] : null;
        const sessions = t.sessions || [];
        const sessionsHtml = sessions.length
            ? `<ul class="today-sessions">${sessions.map(s => `
                    <li class="${s.passed ? 'is-passed' : 'is-retry'}">
                        <span class="today-session-kind">${esc(s.kind)}</span>
                        <span class="today-session-title">${esc(s.title)}</span>
                        <span class="today-session-grade">${esc(s.evaluation || '')}</span>
                        <span class="today-session-points">${s.points > 0 ? '+' + s.points : '—'}</span>
                    </li>`).join('')}</ul>`
            : '';
        const month = t.month;

        return `
            <article class="today-card${compact ? ' is-compact' : ''}">
                <header class="today-head">
                    <div class="today-avatar">${initial(t.fullName)}</div>
                    <div class="today-who">
                        <strong>${compact ? esc(t.fullName) : 'يومك'}</strong>
                        <span>${esc(t.dateLabel)}${t.circleName ? ' • ' + esc(t.circleName) : ''}</span>
                    </div>
                    ${att ? `<span class="today-att ${att.cls}">${ic(att.icon, 14)} ${esc(t.attendance.label)}</span>`
                          : `<span class="today-att is-none">لم يُسجَّل الحضور</span>`}
                </header>
                <p class="today-message">${esc(t.message)}</p>
                ${sessionsHtml}
                <div class="today-stats">
                    <div class="today-stat is-points">
                        <span class="today-stat-value">${t.pointsToday > 0 ? '+' + t.pointsToday : '0'}</span>
                        <span class="today-stat-label">نقاط اليوم</span>
                    </div>
                    <div class="today-stat">
                        <span class="today-stat-value">${month ? (month.isLeader ? '★ 1' : month.rank) : '—'}</span>
                        <span class="today-stat-label">${month ? `الترتيب من ${month.studentCount}` : 'الترتيب'}</span>
                    </div>
                    <div class="today-stat">
                        <span class="today-stat-value">${t.totalPoints}</span>
                        <span class="today-stat-label">مجموع النقاط</span>
                    </div>
                </div>
                ${t.nextLesson ? `
                <div class="today-next">
                    ${ic('book-open', 16)}
                    <span>الدرس القادم: <strong>${esc(t.nextLesson.text)}</strong></span>
                </div>` : ''}
            </article>`;
    }

    function renderMonth(w, mine) {
        if (!w?.hasCircle) return '';
        const top = w.top || [];
        const prevStars = w.previousMonth?.stars || [];
        const amStar = prevStars.some(s => s.isMe);
        const motivate = w.isLeader
            ? 'أنت متصدر الحلقة هذا الشهر! حافظ على مكانك 🌟'
            : w.pointsToNext > 0
                ? `${w.pointsToNext} نقطة فقط وتتقدّم للمركز ${w.rank - 1}`
                : 'سمّع اليوم لتدخل قائمة المتصدرين';

        return `
            <article class="month-card">
                <header>
                    <h3>${ic('award', 18)} ${mine ? 'ترتيبي هذا الشهر' : 'ترتيب الحلقة هذا الشهر'}</h3>
                    <span>${esc(w.monthLabel)}</span>
                </header>
                ${w.rank ? `
                <div class="month-me${w.isLeader ? ' is-leader' : ''}">
                    <div class="month-me-rank">${w.isLeader ? '★' : w.rank}</div>
                    <div>
                        <strong>${w.isLeader ? 'المركز الأول' : 'المركز ' + w.rank} من ${w.studentCount}</strong>
                        <span>${w.points} نقطة هذا الشهر</span>
                    </div>
                </div>
                <p class="month-motivate">${esc(motivate)}</p>` : ''}
                ${top.length ? `<ol class="star-ranking">${top.map(r => `
                    <li class="${r.isMe ? 'is-me' : ''}">
                        <span class="star-rank">${medal(r.rank)}</span>
                        <span class="star-name">${esc(r.isMe ? r.fullName + ' (أنا)' : r.fullName)}</span>
                        <span class="star-points">${r.points}</span>
                    </li>`).join('')}</ol>` : ''}
                ${prevStars.length ? `
                <div class="month-prev${amStar ? ' is-me' : ''}">
                    <span class="star-prev-badge">★</span>
                    <span>${amStar ? 'كنتَ نجم الحلقة الشهر الماضي، ما شاء الله!' : 'نجم الشهر الماضي: ' + esc(prevStars.map(s => firstName(s.fullName)).join(' و'))}
                    ${w.previousMonth.reward ? ` — كُرّم بـ${esc(w.previousMonth.reward)}` : ''}</span>
                </div>` : ''}
                ${w.starCount > 0 ? `<p class="month-stars-count">${'★'.repeat(Math.min(w.starCount, 10))} <span>${mine ? 'كنتَ' : 'كان'} نجم الحلقة ${w.starCount} ${w.starCount === 1 ? 'مرة' : 'مرات'}</span></p>` : ''}
            </article>`;
    }

    async function loadStudentToday() {
        const todayEl = document.getElementById('studentTodayCard');
        const monthEl = document.getElementById('studentMonthCard');
        if (!todayEl || role() !== 'Student') return;
        todayEl.innerHTML = '<div class="today-card is-loading"></div>';
        const [today, month] = await Promise.all([
            apiFetch('/today/my').catch(() => null),
            apiFetch('/circle-stars/my').catch(() => null)
        ]);
        todayEl.innerHTML = today ? renderToday(today) : '';
        if (monthEl) monthEl.innerHTML = month ? renderMonth(month, true) : '';
    }

    /**
     * قسم «اليوم» داخل بطاقة الابن نفسها (لا بطاقة منفصلة): الحضور، العبارة، الجلسات، ونقاط اليوم والترتيب.
     * الدرس القادم لا يتكرر هنا لأن البطاقة تعرض موضع الحفظ الحالي أصلاً.
     */
    function renderTodayStrip(t) {
        const att = t.attendance ? ATTENDANCE_LOOK[t.attendance.status] : null;
        const sessions = t.sessions || [];
        const month = t.month;
        return `
            <div class="child-today-head">
                <span class="child-today-title">${ic('sun', 15)} اليوم <small>${esc(t.dateLabel)}</small></span>
                ${att ? `<span class="today-att ${att.cls}">${ic(att.icon, 13)} ${esc(t.attendance.label)}</span>`
                      : `<span class="today-att is-none">لم يُسجَّل الحضور</span>`}
            </div>
            <p class="child-today-message">${esc(t.message)}</p>
            ${sessions.length ? `<ul class="today-sessions">${sessions.map(s => `
                <li class="${s.passed ? 'is-passed' : 'is-retry'}">
                    <span class="today-session-kind">${esc(s.kind)}</span>
                    <span class="today-session-title">${esc(s.title)}</span>
                    <span class="today-session-grade">${esc(s.evaluation || '')}</span>
                    <span class="today-session-points">${s.points > 0 ? '+' + s.points : '—'}</span>
                </li>`).join('')}</ul>` : ''}
            <div class="child-today-stats">
                <span><strong>${t.pointsToday > 0 ? '+' + t.pointsToday : '0'}</strong> نقاط اليوم</span>
                ${month ? `<span><strong>${month.isLeader ? '★ 1' : month.rank}</strong> من ${month.studentCount} في الحلقة هذا الشهر</span>` : ''}
            </div>`;
    }

    async function renderParentToday(children) {
        if (!Array.isArray(children)) return;
        await Promise.all(children.map(async c => {
            const slot = document.querySelector(`[data-today-for="${Number(c.id)}"]`);
            if (!slot) return;
            const t = await apiFetch(`/today/${Number(c.id)}`).catch(() => null);
            if (t) slot.innerHTML = renderTodayStrip(t);
            else slot.remove(); // ميزة مساندة: لا نترك فراغاً عند تعذّر التحميل
        }));
    }

    global.NoorEngagement = { loadStaffStars, openAward, saveAward, loadStudentToday, renderParentToday, renderMonth };
})(window);
