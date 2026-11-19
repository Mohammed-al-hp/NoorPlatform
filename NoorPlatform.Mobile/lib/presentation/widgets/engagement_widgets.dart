import 'package:flutter/material.dart';

import '../../config/theme.dart';
import '../../data/models/engagement_models.dart';
import '../../di/injection_container.dart';
import '../../domain/repositories/portal_repository.dart';
import '../../domain/repositories/teacher_repository.dart';

/// بطاقة «اليوم» للطالب أو لأحد أبناء ولي الأمر: الحضور، الجلسات، النقاط، الدرس القادم، وعبارة تلخّص اليوم.
/// [studentId] = null للطالب نفسه.
class TodayCard extends StatefulWidget {
  final int? studentId;
  /// يُظهر اسم الطالب في الرأس (لولي الأمر الذي له أكثر من ابن).
  final bool showName;
  const TodayCard({super.key, this.studentId, this.showName = false});

  @override
  State<TodayCard> createState() => _TodayCardState();
}

class _TodayCardState extends State<TodayCard> {
  late Future<TodayModel?> _future = _load();

  Future<TodayModel?> _load() async {
    final res = await sl<PortalRepository>().getToday(studentId: widget.studentId);
    return res.fold((_) => null, (v) => v);
  }

  @override
  void didUpdateWidget(covariant TodayCard oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.studentId != widget.studentId) _future = _load();
  }

  @override
  Widget build(BuildContext context) {
    return FutureBuilder<TodayModel?>(
      future: _future,
      builder: (context, snap) {
        if (snap.connectionState != ConnectionState.done) return const _CardSkeleton(height: 210);
        final t = snap.data;
        if (t == null) return const SizedBox.shrink(); // ميزة مساندة: لا نشغل الشاشة بخطأ
        return _TodayView(t: t, showName: widget.showName);
      },
    );
  }
}

class _TodayView extends StatelessWidget {
  final TodayModel t;
  final bool showName;
  const _TodayView({required this.t, required this.showName});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final dark = theme.brightness == Brightness.dark;
    return _Panel(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              _Avatar(name: t.fullName),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(showName ? t.fullName : 'يومك', style: theme.textTheme.titleMedium),
                    Text(
                      [t.dateLabel, if (t.circleName != null) t.circleName!].join(' • '),
                      style: theme.textTheme.bodySmall,
                    ),
                  ],
                ),
              ),
              AttendancePill(status: t.attendanceStatus, label: t.attendanceLabel),
            ],
          ),
          const SizedBox(height: 12),
          Container(
            padding: const EdgeInsets.all(12),
            decoration: BoxDecoration(
              color: dark ? NoorTheme.primaryGreen.withValues(alpha: 0.25) : NoorTheme.greenSoft,
              borderRadius: BorderRadius.circular(NoorTheme.radiusMd),
            ),
            child: Text(t.message, style: theme.textTheme.bodyLarge?.copyWith(fontWeight: FontWeight.w700, height: 1.6)),
          ),
          if (t.sessions.isNotEmpty) ...[
            const SizedBox(height: 10),
            for (final s in t.sessions) _SessionRow(session: s),
          ],
          const SizedBox(height: 12),
          Row(
            children: [
              _MiniStat(value: t.pointsToday > 0 ? '+${t.pointsToday}' : '0', label: 'نقاط اليوم', highlight: true),
              const SizedBox(width: 8),
              _MiniStat(
                value: t.weekRank == null ? '—' : (t.isWeekLeader ? '★ 1' : '${t.weekRank}'),
                label: t.weekRank == null ? 'الترتيب' : 'الترتيب من ${t.weekStudentCount}',
              ),
              const SizedBox(width: 8),
              _MiniStat(value: '${t.totalPoints}', label: 'مجموع النقاط'),
            ],
          ),
          if (t.nextLesson != null) ...[
            const SizedBox(height: 10),
            Row(
              children: [
                const Icon(Icons.menu_book_rounded, size: 18, color: NoorTheme.primaryGreenLight),
                const SizedBox(width: 6),
                Expanded(
                  child: Text.rich(TextSpan(children: [
                    const TextSpan(text: 'الدرس القادم: '),
                    TextSpan(text: t.nextLesson, style: const TextStyle(fontWeight: FontWeight.w700)),
                  ])),
                ),
              ],
            ),
          ],
        ],
      ),
    );
  }
}

class _SessionRow extends StatelessWidget {
  final TodaySessionModel session;
  const _SessionRow({required this.session});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final color = session.passed ? NoorTheme.success : NoorTheme.error;
    return Container(
      margin: const EdgeInsets.only(bottom: 6),
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
      decoration: BoxDecoration(
        color: theme.colorScheme.surfaceContainerHighest.withValues(alpha: 0.5),
        borderRadius: BorderRadius.circular(NoorTheme.radiusSm + 2),
      ),
      child: Row(
        children: [
          Icon(session.passed ? Icons.check_circle_rounded : Icons.replay_rounded, size: 18, color: color),
          const SizedBox(width: 8),
          Expanded(
            child: Text('${session.kind}: ${session.title}', maxLines: 1, overflow: TextOverflow.ellipsis,
                style: theme.textTheme.bodyMedium?.copyWith(fontWeight: FontWeight.w600)),
          ),
          if (session.evaluation.isNotEmpty)
            Padding(
              padding: const EdgeInsetsDirectional.only(start: 6),
              child: Text(session.evaluation, style: theme.textTheme.bodySmall?.copyWith(color: color)),
            ),
          const SizedBox(width: 8),
          Text(session.points > 0 ? '+${session.points}' : '—',
              style: theme.textTheme.labelLarge?.copyWith(color: color, fontWeight: FontWeight.w800)),
        ],
      ),
    );
  }
}

/// شارة حالة الحضور الملونة.
class AttendancePill extends StatelessWidget {
  final String? status;
  final String? label;
  const AttendancePill({super.key, this.status, this.label});

  @override
  Widget build(BuildContext context) {
    final (Color color, IconData icon) = switch (status) {
      'Present' => (NoorTheme.success, Icons.check_circle_rounded),
      'Late' => (NoorTheme.warning, Icons.schedule_rounded),
      'ExcusedAbsence' => (NoorTheme.info, Icons.event_available_rounded),
      'UnexcusedAbsence' => (NoorTheme.error, Icons.cancel_rounded),
      _ => (NoorTheme.textSecondary, Icons.remove_circle_outline_rounded),
    };
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.12),
        borderRadius: BorderRadius.circular(NoorTheme.radiusFull),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 15, color: color),
          const SizedBox(width: 4),
          Text(label ?? 'لم يُسجَّل', style: TextStyle(color: color, fontWeight: FontWeight.w800, fontSize: 12)),
        ],
      ),
    );
  }
}

/// ترتيب الطالب في حلقته هذا الأسبوع، ونجم الأسبوع الماضي، وعدد مرات كونه نجماً.
class WeeklyStandingCard extends StatefulWidget {
  final int? studentId;
  final bool mine;
  const WeeklyStandingCard({super.key, this.studentId, this.mine = true});

  @override
  State<WeeklyStandingCard> createState() => _WeeklyStandingCardState();
}

class _WeeklyStandingCardState extends State<WeeklyStandingCard> {
  late Future<WeeklyStandingModel?> _future = _load();

  Future<WeeklyStandingModel?> _load() async {
    final res = await sl<PortalRepository>().getWeeklyStanding(studentId: widget.studentId);
    return res.fold((_) => null, (v) => v);
  }

  @override
  void didUpdateWidget(covariant WeeklyStandingCard oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.studentId != widget.studentId) _future = _load();
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return FutureBuilder<WeeklyStandingModel?>(
      future: _future,
      builder: (context, snap) {
        if (snap.connectionState != ConnectionState.done) return const _CardSkeleton(height: 160);
        final w = snap.data;
        if (w == null || !w.hasCircle) return const SizedBox.shrink();
        final motivate = w.isLeader
            ? (widget.mine ? 'أنت متصدر الحلقة هذا الأسبوع! حافظ على مكانك 🌟' : 'متصدر الحلقة هذا الأسبوع 🌟')
            : w.pointsToNext > 0
                ? '${w.pointsToNext} نقطة فقط ${widget.mine ? 'وتتقدّم' : 'ويتقدّم'} للمركز ${(w.rank ?? 2) - 1}'
                : (widget.mine ? 'سمّع اليوم لتدخل قائمة المتصدرين' : 'تسميع اليوم يُدخله قائمة المتصدرين');
        return _Panel(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  const Icon(Icons.emoji_events_rounded, color: NoorTheme.accentGold),
                  const SizedBox(width: 6),
                  Expanded(child: Text(widget.mine ? 'ترتيبي هذا الأسبوع' : 'ترتيبه في الحلقة', style: theme.textTheme.titleMedium)),
                  Text(w.weekLabel, style: theme.textTheme.bodySmall),
                ],
              ),
              const SizedBox(height: 12),
              if (w.rank != null) ...[
                Row(
                  children: [
                    _RankBadge(rank: w.rank!, leader: w.isLeader),
                    const SizedBox(width: 12),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(w.isLeader ? 'المركز الأول من ${w.studentCount}' : 'المركز ${w.rank} من ${w.studentCount}',
                              style: theme.textTheme.titleMedium),
                          Text('${w.points} نقطة هذا الأسبوع', style: theme.textTheme.bodySmall),
                        ],
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 8),
                Text(motivate, style: theme.textTheme.bodyMedium?.copyWith(color: NoorTheme.primaryGreenLight, fontWeight: FontWeight.w700)),
              ],
              if (w.top.isNotEmpty) ...[
                const SizedBox(height: 10),
                for (final r in w.top) RankRow(entry: r),
              ],
              if (w.previousStars.isNotEmpty) ...[
                const SizedBox(height: 8),
                _PreviousStarLine(w: w, mine: widget.mine),
              ],
              if (w.starCount > 0) ...[
                const SizedBox(height: 8),
                Text(
                  '${'★' * w.starCount.clamp(1, 10)}  ${widget.mine ? 'كنتَ' : 'كان'} نجم الحلقة ${w.starCount} ${w.starCount == 1 ? 'مرة' : 'مرات'}',
                  style: theme.textTheme.bodySmall?.copyWith(color: NoorTheme.accentGold, fontWeight: FontWeight.w700),
                ),
              ],
            ],
          ),
        );
      },
    );
  }
}

class _PreviousStarLine extends StatelessWidget {
  final WeeklyStandingModel w;
  final bool mine;
  const _PreviousStarLine({required this.w, required this.mine});

  @override
  Widget build(BuildContext context) {
    final names = w.previousStars.map((s) => s.fullName.split(' ').first).join(' و');
    final text = w.wasPreviousStar
        ? (mine ? 'كنتَ نجم الحلقة الأسبوع الماضي، ما شاء الله!' : 'كان نجم الحلقة الأسبوع الماضي، ما شاء الله!')
        : 'نجم الأسبوع الماضي: $names';
    return Container(
      padding: const EdgeInsets.all(10),
      decoration: BoxDecoration(
        color: NoorTheme.accentGold.withValues(alpha: w.wasPreviousStar ? 0.16 : 0.08),
        borderRadius: BorderRadius.circular(NoorTheme.radiusMd),
      ),
      child: Row(
        children: [
          const _StarBadge(size: 28),
          const SizedBox(width: 8),
          Expanded(child: Text(w.previousReward == null ? text : '$text — كُرّم بـ${w.previousReward}')),
        ],
      ),
    );
  }
}

/// سطر في قائمة الترتيب: ميدالية للثلاثة الأوائل ثم الرقم.
class RankRow extends StatelessWidget {
  final RankEntry entry;
  const RankRow({super.key, required this.entry});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final medal = switch (entry.rank) { 1 => '🥇', 2 => '🥈', 3 => '🥉', _ => null };
    return Container(
      margin: const EdgeInsets.only(bottom: 6),
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
      decoration: BoxDecoration(
        color: entry.isMe
            ? NoorTheme.primaryGreen.withValues(alpha: 0.12)
            : entry.rank == 1
                ? NoorTheme.accentGold.withValues(alpha: 0.12)
                : theme.colorScheme.surfaceContainerHighest.withValues(alpha: 0.5),
        borderRadius: BorderRadius.circular(NoorTheme.radiusSm + 2),
        border: entry.isMe ? Border.all(color: NoorTheme.primaryGreen) : null,
      ),
      child: Row(
        children: [
          SizedBox(
            width: 30,
            child: medal != null
                ? Text(medal, style: const TextStyle(fontSize: 20), textAlign: TextAlign.center)
                : Text('${entry.rank}', textAlign: TextAlign.center, style: theme.textTheme.labelLarge),
          ),
          const SizedBox(width: 8),
          Expanded(
            child: Text(entry.isMe ? '${entry.fullName} (أنا)' : entry.fullName,
                maxLines: 1, overflow: TextOverflow.ellipsis,
                style: theme.textTheme.bodyMedium?.copyWith(fontWeight: FontWeight.w700)),
          ),
          Text('${entry.points}', style: theme.textTheme.labelLarge?.copyWith(color: NoorTheme.primaryGreenLight, fontWeight: FontWeight.w800)),
        ],
      ),
    );
  }
}

// ═══════════════════════ بطاقة نجوم الحلقات للمحفّظ ═══════════════════════

/// متصدرو هذا الأسبوع في كل حلقة، ونجم الأسبوع الماضي مع زر «تكريم».
class TeacherWeeklyStarsCard extends StatefulWidget {
  const TeacherWeeklyStarsCard({super.key});

  @override
  State<TeacherWeeklyStarsCard> createState() => _TeacherWeeklyStarsCardState();
}

class _TeacherWeeklyStarsCardState extends State<TeacherWeeklyStarsCard> {
  late Future<List<CircleStarsModel>> _future = _load();

  Future<List<CircleStarsModel>> _load() async {
    final res = await sl<TeacherRepository>().getWeeklyStars();
    return res.fold((_) => const <CircleStarsModel>[], (v) => v);
  }

  void _reload() => setState(() => _future = _load());

  Future<void> _award(CircleStarsModel circle, RankEntry star) async {
    final reward = await showModalBottomSheet<String>(
      context: context,
      isScrollControlled: true,
      builder: (_) => _AwardSheet(studentName: star.fullName, circleName: circle.circleName, points: star.points),
    );
    if (reward == null || !mounted) return;
    final res = await sl<TeacherRepository>().awardWeeklyStar(
      circleId: circle.circleId,
      studentId: star.studentId,
      weekStart: circle.previousWeek.weekStart,
      reward: reward,
    );
    if (!mounted) return;
    res.fold(
      (f) => ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(f.message), backgroundColor: NoorTheme.error)),
      (msg) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(msg)));
        _reload();
      },
    );
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return FutureBuilder<List<CircleStarsModel>>(
      future: _future,
      builder: (context, snap) {
        if (snap.connectionState != ConnectionState.done) return const _CardSkeleton(height: 180);
        final circles = snap.data ?? const [];
        if (circles.isEmpty) return const SizedBox.shrink();
        return _Panel(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  const Icon(Icons.emoji_events_rounded, color: NoorTheme.accentGold),
                  const SizedBox(width: 6),
                  Expanded(child: Text('نجوم الحلقات', style: theme.textTheme.titleMedium)),
                  Text(circles.first.currentWeek.weekLabel, style: theme.textTheme.bodySmall),
                ],
              ),
              for (final c in circles) _CircleStarsSection(circle: c, onAward: (s) => _award(c, s)),
            ],
          ),
        );
      },
    );
  }
}

class _CircleStarsSection extends StatelessWidget {
  final CircleStarsModel circle;
  final ValueChanged<RankEntry> onAward;
  const _CircleStarsSection({required this.circle, required this.onAward});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final leaders = circle.currentWeek.ranking.where((r) => r.points > 0).toList();
    final prev = circle.previousWeek;
    return Padding(
      padding: const EdgeInsets.only(top: 14),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text('${circle.circleName} • ${circle.studentCount} طالب',
              style: theme.textTheme.labelLarge?.copyWith(color: NoorTheme.primaryGreenLight)),
          const SizedBox(height: 6),
          if (leaders.isEmpty)
            Text('لم تُسجَّل نقاط هذا الأسبوع بعد — أول تسميع يصنع المتصدر!', style: theme.textTheme.bodySmall)
          else
            for (final r in leaders) RankRow(entry: r),
          const SizedBox(height: 6),
          if (prev.stars.isNotEmpty)
            for (final s in prev.stars)
              Container(
                margin: const EdgeInsets.only(top: 4),
                padding: const EdgeInsets.all(10),
                decoration: BoxDecoration(
                  color: NoorTheme.accentGold.withValues(alpha: 0.10),
                  borderRadius: BorderRadius.circular(NoorTheme.radiusMd),
                ),
                child: Row(
                  children: [
                    const _StarBadge(size: 30),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text('نجم الأسبوع الماضي: ${s.fullName}', style: theme.textTheme.bodyMedium?.copyWith(fontWeight: FontWeight.w700)),
                          Text(
                            prev.isAwarded ? 'كُرّم بـ: ${prev.reward}' : '${s.points} نقطة',
                            style: theme.textTheme.bodySmall,
                          ),
                        ],
                      ),
                    ),
                    if (prev.isAwarded)
                      const Icon(Icons.check_circle_rounded, color: NoorTheme.success)
                    else
                      FilledButton.tonalIcon(
                        onPressed: () => onAward(s),
                        icon: const Icon(Icons.card_giftcard_rounded, size: 18),
                        label: const Text('تكريم'),
                      ),
                  ],
                ),
              ),
        ],
      ),
    );
  }
}

class _AwardSheet extends StatefulWidget {
  final String studentName;
  final String circleName;
  final int points;
  const _AwardSheet({required this.studentName, required this.circleName, required this.points});

  @override
  State<_AwardSheet> createState() => _AwardSheetState();
}

class _AwardSheetState extends State<_AwardSheet> {
  static const _quick = ['مصحف', 'كتاب نافع', 'شهادة تقدير', 'هدية رمزية'];
  final _ctrl = TextEditingController();

  @override
  void dispose() {
    _ctrl.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Padding(
      padding: EdgeInsets.only(left: 20, right: 20, top: 20, bottom: MediaQuery.of(context).viewInsets.bottom + 20),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          const Center(child: _StarBadge(size: 64)),
          const SizedBox(height: 10),
          Text(widget.studentName, textAlign: TextAlign.center, style: theme.textTheme.titleLarge),
          Text('${widget.circleName} — ${widget.points} نقطة', textAlign: TextAlign.center, style: theme.textTheme.bodySmall),
          const SizedBox(height: 16),
          Text('ما المكافأة التي سلّمتها؟', style: theme.textTheme.titleSmall),
          const SizedBox(height: 8),
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: [
              for (final q in _quick)
                ChoiceChip(
                  label: Text(q),
                  selected: _ctrl.text == q,
                  onSelected: (_) => setState(() => _ctrl.text = q),
                ),
            ],
          ),
          const SizedBox(height: 10),
          TextField(
            controller: _ctrl,
            maxLength: 200,
            onChanged: (_) => setState(() {}),
            decoration: const InputDecoration(labelText: 'أو اكتبها هنا'),
          ),
          Text('يصل للطالب وولي أمره إشعار تهنئة بالمكافأة.', style: theme.textTheme.bodySmall),
          const SizedBox(height: 12),
          FilledButton.icon(
            onPressed: _ctrl.text.trim().isEmpty ? null : () => Navigator.pop(context, _ctrl.text.trim()),
            icon: const Icon(Icons.emoji_events_rounded),
            label: const Text('تسجيل التكريم'),
          ),
        ],
      ),
    );
  }
}

// ═══════════════════════ طلب الإذن ═══════════════════════

/// شريط طلب الإذن داخل المحادثة: اليوم، الطالب، الحالة، وأزرار القرار للمحفّظ.
class LeaveBanner extends StatelessWidget {
  final LeaveInfo leave;
  final VoidCallback? onApprove;
  final VoidCallback? onReject;
  const LeaveBanner({super.key, required this.leave, this.onApprove, this.onReject});

  static String dayLabel(String ymd) {
    final now = DateTime.now().toUtc().add(const Duration(hours: 2));
    String fmt(DateTime d) => '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';
    final today = fmt(now);
    if (ymd == today) return 'اليوم';
    if (ymd == fmt(now.add(const Duration(days: 1)))) return 'غداً';
    if (ymd == fmt(now.subtract(const Duration(days: 1)))) return 'أمس';
    final p = ymd.split('-');
    return p.length == 3 ? '${p[2]}/${p[1]}/${p[0]}' : ymd;
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final (Color color, String label, IconData icon) = switch (leave.status) {
      LeaveStatus.pending => (NoorTheme.warning, 'بانتظار الرد', Icons.schedule_rounded),
      LeaveStatus.approved => (NoorTheme.success, 'تمت الموافقة', Icons.check_circle_rounded),
      LeaveStatus.rejected => (NoorTheme.error, 'لم تتم الموافقة', Icons.cancel_rounded),
    };
    final canDecide = leave.status == LeaveStatus.pending && onApprove != null;
    return Container(
      margin: const EdgeInsets.symmetric(vertical: 8),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.08),
        borderRadius: BorderRadius.circular(NoorTheme.radiusMd),
        border: Border.all(color: color.withValues(alpha: 0.35)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              const Icon(Icons.event_note_rounded, color: NoorTheme.accentGold),
              const SizedBox(width: 8),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('طلب إذن${leave.studentName != null ? ' — ${leave.studentName}' : ''}',
                        style: theme.textTheme.titleSmall),
                    Text(dayLabel(leave.leaveDate), style: theme.textTheme.bodySmall),
                  ],
                ),
              ),
              Icon(icon, size: 16, color: color),
              const SizedBox(width: 4),
              Text(label, style: TextStyle(color: color, fontWeight: FontWeight.w800, fontSize: 12)),
            ],
          ),
          if (canDecide) ...[
            const SizedBox(height: 10),
            Row(
              children: [
                Expanded(
                  child: FilledButton.icon(
                    onPressed: onApprove,
                    icon: const Icon(Icons.check_rounded),
                    label: const Text('موافقة'),
                  ),
                ),
                const SizedBox(width: 8),
                Expanded(
                  child: OutlinedButton.icon(
                    onPressed: onReject,
                    style: OutlinedButton.styleFrom(foregroundColor: NoorTheme.error),
                    icon: const Icon(Icons.close_rounded),
                    label: const Text('رفض'),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 4),
            Text('الموافقة تسجّل الطالب «غائب بإذن» في ذلك اليوم تلقائياً', style: theme.textTheme.bodySmall),
          ],
        ],
      ),
    );
  }
}

// ═══════════════════════ عناصر مشتركة ═══════════════════════

class _Panel extends StatelessWidget {
  final Widget child;
  const _Panel({required this.child});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Container(
      width: double.infinity,
      margin: const EdgeInsets.only(bottom: NoorTheme.spacingMd),
      padding: const EdgeInsets.all(NoorTheme.spacingMd),
      decoration: BoxDecoration(
        color: theme.colorScheme.surface,
        borderRadius: BorderRadius.circular(NoorTheme.radiusLg + 4),
        border: Border.all(color: theme.colorScheme.outlineVariant.withValues(alpha: 0.7)),
        boxShadow: NoorTheme.cardShadow,
      ),
      child: child,
    );
  }
}

class _CardSkeleton extends StatelessWidget {
  final double height;
  const _CardSkeleton({required this.height});

  @override
  Widget build(BuildContext context) => Container(
        height: height,
        margin: const EdgeInsets.only(bottom: NoorTheme.spacingMd),
        decoration: BoxDecoration(
          color: Theme.of(context).colorScheme.surfaceContainerHighest.withValues(alpha: 0.4),
          borderRadius: BorderRadius.circular(NoorTheme.radiusLg + 4),
        ),
      );
}

class _Avatar extends StatelessWidget {
  final String name;
  const _Avatar({required this.name});

  @override
  Widget build(BuildContext context) => Container(
        width: 44,
        height: 44,
        alignment: Alignment.center,
        decoration: const BoxDecoration(gradient: NoorTheme.primaryGradient, shape: BoxShape.circle),
        child: Text(name.trim().isEmpty ? '؟' : name.trim().characters.first,
            style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w800, fontSize: 18)),
      );
}

class _MiniStat extends StatelessWidget {
  final String value;
  final String label;
  final bool highlight;
  const _MiniStat({required this.value, required this.label, this.highlight = false});

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Expanded(
      child: Container(
        padding: const EdgeInsets.symmetric(vertical: 10),
        decoration: BoxDecoration(
          color: highlight
              ? NoorTheme.accentGold.withValues(alpha: 0.14)
              : theme.colorScheme.surfaceContainerHighest.withValues(alpha: 0.5),
          borderRadius: BorderRadius.circular(NoorTheme.radiusMd),
        ),
        child: Column(
          children: [
            Text(value, style: theme.textTheme.titleLarge?.copyWith(
                fontWeight: FontWeight.w800, color: highlight ? NoorTheme.accentGold : null)),
            Text(label, style: theme.textTheme.bodySmall, textAlign: TextAlign.center),
          ],
        ),
      ),
    );
  }
}

class _RankBadge extends StatelessWidget {
  final int rank;
  final bool leader;
  const _RankBadge({required this.rank, required this.leader});

  @override
  Widget build(BuildContext context) => Container(
        width: 52,
        height: 52,
        alignment: Alignment.center,
        decoration: BoxDecoration(
          gradient: leader ? NoorTheme.goldGradient : NoorTheme.primaryGradient,
          shape: BoxShape.circle,
        ),
        child: Text(leader ? '★' : '$rank',
            style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w800, fontSize: 22)),
      );
}

class _StarBadge extends StatelessWidget {
  final double size;
  const _StarBadge({required this.size});

  @override
  Widget build(BuildContext context) => Container(
        width: size,
        height: size,
        alignment: Alignment.center,
        decoration: const BoxDecoration(gradient: NoorTheme.goldGradient, shape: BoxShape.circle),
        child: Icon(Icons.star_rounded, color: Colors.white, size: size * 0.62),
      );
}

// ═══════════════════════ اختيار التقدير ═══════════════════════

/// التقدير أزراراً كبيرة ملوّنة بدل قائمة منسدلة: لون ورمز يُقرأ بنظرة، ومريح للمس.
class GradePicker extends StatelessWidget {
  final List<String> grades;
  final String value;
  final ValueChanged<String> onChanged;
  const GradePicker({super.key, required this.grades, required this.value, required this.onChanged});

  static (Color, IconData, String) lookFor(String grade) {
    if (grade.contains('ضعيف') || grade.contains('يحتاج')) {
      return (NoorTheme.error, Icons.replay_rounded, 'يحتاج إعادة');
    }
    if (grade.contains('ممتاز')) return (NoorTheme.success, Icons.star_rounded, grade);
    if (grade.startsWith('جيد جد')) return (NoorTheme.primaryGreenLight, Icons.done_all_rounded, grade);
    if (grade.contains('مقبول')) return (NoorTheme.warning, Icons.horizontal_rule_rounded, grade);
    return (NoorTheme.accentGold, Icons.check_rounded, grade);
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Padding(
          padding: const EdgeInsets.only(top: 12, bottom: 8),
          child: Text('كيف كان التسميع؟', style: theme.textTheme.titleSmall),
        ),
        GridView.count(
          crossAxisCount: grades.length > 4 ? 3 : 2,
          shrinkWrap: true,
          physics: const NeverScrollableScrollPhysics(),
          mainAxisSpacing: 8,
          crossAxisSpacing: 8,
          childAspectRatio: 2.4,
          children: [
            for (final g in grades)
              Builder(builder: (context) {
                final (color, icon, label) = lookFor(g);
                final selected = g == value;
                return Semantics(
                  selected: selected,
                  button: true,
                  label: g,
                  child: InkWell(
                    borderRadius: BorderRadius.circular(NoorTheme.radiusMd),
                    onTap: () => onChanged(g),
                    child: AnimatedContainer(
                      duration: const Duration(milliseconds: 150),
                      alignment: Alignment.center,
                      decoration: BoxDecoration(
                        color: selected ? color.withValues(alpha: 0.14) : theme.colorScheme.surface,
                        borderRadius: BorderRadius.circular(NoorTheme.radiusMd),
                        border: Border.all(color: selected ? color : theme.colorScheme.outlineVariant, width: selected ? 2 : 1),
                      ),
                      child: Row(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          Icon(icon, color: color, size: 20),
                          const SizedBox(width: 6),
                          Flexible(
                            child: Text(label,
                                overflow: TextOverflow.ellipsis,
                                style: TextStyle(fontWeight: FontWeight.w800, color: selected ? color : null)),
                          ),
                        ],
                      ),
                    ),
                  ),
                );
              }),
          ],
        ),
        if (value.contains('ضعيف') || value.contains('يحتاج'))
          Padding(
            padding: const EdgeInsets.only(top: 6),
            child: Text('جلسة تُعاد: لا تمنح نقاطاً، ويُعيد الطالب المقطع لاحقاً',
                style: theme.textTheme.bodySmall?.copyWith(color: NoorTheme.error, fontWeight: FontWeight.w700)),
          ),
      ],
    );
  }
}
