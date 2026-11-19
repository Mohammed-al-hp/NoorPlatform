import '../../core/network/api_response_helper.dart';

/// حالة طلب الإذن كما يرسلها الخادم: Pending | Approved | Rejected.
enum LeaveStatus { pending, approved, rejected }

LeaveStatus? parseLeaveStatus(dynamic v) => switch (toStr(v)) {
      'Pending' => LeaveStatus.pending,
      'Approved' => LeaveStatus.approved,
      'Rejected' => LeaveStatus.rejected,
      _ => null,
    };

/// حقول طلب الإذن المشتركة بين محادثة الأسرة وصندوق المحفّظ.
class LeaveInfo {
  final String? studentName;
  final String leaveDate; // yyyy-MM-dd
  final LeaveStatus status;

  const LeaveInfo({required this.leaveDate, required this.status, this.studentName});

  /// null إن لم تكن الرسالة طلب إذن.
  static LeaveInfo? fromJson(Map<String, dynamic> j) {
    if (toStr(j['kind']) != 'LeaveRequest') return null;
    final date = toStr(j['leaveDate']);
    return LeaveInfo(
      leaveDate: date.length >= 10 ? date.substring(0, 10) : date,
      status: parseLeaveStatus(j['leaveStatus']) ?? LeaveStatus.pending,
      studentName: j['studentName'] == null ? null : toStr(j['studentName']),
    );
  }
}

/// خيارات نافذة رسالة جديدة: محفّظو الأسرة، والطلاب الذين يمكن طلب إذن لهم.
class ComposeOptionsModel {
  final List<NamedItem> teachers;
  final List<NamedItem> students;
  final String? leaveMinDate;
  final String? leaveMaxDate;

  const ComposeOptionsModel({
    this.teachers = const [],
    this.students = const [],
    this.leaveMinDate,
    this.leaveMaxDate,
  });

  factory ComposeOptionsModel.fromJson(Map<String, dynamic> j) => ComposeOptionsModel(
        teachers: ApiResponseHelper.asMapList(j['teachers']).map(NamedItem.fromJson).toList(),
        students: ApiResponseHelper.asMapList(j['students']).map(NamedItem.fromJson).toList(),
        leaveMinDate: j['leaveMinDate'] == null ? null : toStr(j['leaveMinDate']),
        leaveMaxDate: j['leaveMaxDate'] == null ? null : toStr(j['leaveMaxDate']),
      );
}

class NamedItem {
  final int id;
  final String fullName;
  const NamedItem({required this.id, required this.fullName});
  factory NamedItem.fromJson(Map<String, dynamic> j) =>
      NamedItem(id: toInt(j['id']), fullName: toStr(j['fullName']));
}

// ═══════════════════════ بطاقة «اليوم» ═══════════════════════

class TodaySessionModel {
  final String kind;
  final String title;
  final String evaluation;
  final int points;
  final bool passed;

  const TodaySessionModel({
    required this.kind,
    required this.title,
    required this.evaluation,
    required this.points,
    required this.passed,
  });

  factory TodaySessionModel.fromJson(Map<String, dynamic> j) => TodaySessionModel(
        kind: toStr(j['kind']),
        title: toStr(j['title']),
        evaluation: toStr(j['evaluation']),
        points: toInt(j['points']),
        passed: toBool(j['passed']),
      );
}

class TodayModel {
  final int studentId;
  final String fullName;
  final String? circleName;
  final String dateLabel;
  /// Present | Late | ExcusedAbsence | UnexcusedAbsence، أو null إن لم يُسجَّل.
  final String? attendanceStatus;
  final String? attendanceLabel;
  final List<TodaySessionModel> sessions;
  final int pointsToday;
  final int totalPoints;
  final String? nextLesson;
  final int? monthRank;
  final int monthStudentCount;
  final bool isMonthLeader;
  final String message;

  const TodayModel({
    required this.studentId,
    required this.fullName,
    required this.dateLabel,
    required this.message,
    this.circleName,
    this.attendanceStatus,
    this.attendanceLabel,
    this.sessions = const [],
    this.pointsToday = 0,
    this.totalPoints = 0,
    this.nextLesson,
    this.monthRank,
    this.monthStudentCount = 0,
    this.isMonthLeader = false,
  });

  factory TodayModel.fromJson(Map<String, dynamic> j) {
    final att = j['attendance'] is Map ? Map<String, dynamic>.from(j['attendance']) : null;
    final next = j['nextLesson'] is Map ? Map<String, dynamic>.from(j['nextLesson']) : null;
    final month = j['month'] is Map ? Map<String, dynamic>.from(j['month']) : null;
    return TodayModel(
      studentId: toInt(j['studentId']),
      fullName: toStr(j['fullName']),
      circleName: j['circleName'] == null ? null : toStr(j['circleName']),
      dateLabel: toStr(j['dateLabel']),
      attendanceStatus: att == null ? null : toStr(att['status']),
      attendanceLabel: att == null ? null : toStr(att['label']),
      sessions: ApiResponseHelper.asMapList(j['sessions']).map(TodaySessionModel.fromJson).toList(),
      pointsToday: toInt(j['pointsToday']),
      totalPoints: toInt(j['totalPoints']),
      nextLesson: next == null ? null : toStr(next['text']),
      monthRank: month == null ? null : toInt(month['rank']),
      monthStudentCount: month == null ? 0 : toInt(month['studentCount']),
      isMonthLeader: month != null && toBool(month['isLeader']),
      message: toStr(j['message']),
    );
  }
}

// ═══════════════════════ ترتيب الشهر ونجم الحلقة ═══════════════════════

class RankEntry {
  final int rank;
  final int studentId;
  final String fullName;
  final int points;
  final bool isMe;

  const RankEntry({
    required this.rank,
    required this.studentId,
    required this.fullName,
    required this.points,
    this.isMe = false,
  });

  factory RankEntry.fromJson(Map<String, dynamic> j) => RankEntry(
        rank: toInt(j['rank']),
        studentId: toInt(j['studentId']),
        fullName: toStr(j['fullName']),
        points: toInt(j['points']),
        isMe: toBool(j['isMe']),
      );
}

/// ترتيب الطالب في حلقته هذا الشهر (GET /api/circle-stars/my أو /student/{id}).
class MonthlyStandingModel {
  final bool hasCircle;
  final String circleName;
  final String monthLabel;
  final int? rank;
  final int studentCount;
  final int points;
  final int pointsToNext;
  final bool isLeader;
  final List<RankEntry> top;
  final List<RankEntry> previousStars;
  final String? previousReward;
  final int starCount;

  const MonthlyStandingModel({
    required this.hasCircle,
    this.circleName = '',
    this.monthLabel = '',
    this.rank,
    this.studentCount = 0,
    this.points = 0,
    this.pointsToNext = 0,
    this.isLeader = false,
    this.top = const [],
    this.previousStars = const [],
    this.previousReward,
    this.starCount = 0,
  });

  bool get wasPreviousStar => previousStars.any((s) => s.isMe);

  factory MonthlyStandingModel.fromJson(Map<String, dynamic> j) {
    if (!toBool(j['hasCircle'])) return const MonthlyStandingModel(hasCircle: false);
    final prev = j['previousMonth'] is Map ? Map<String, dynamic>.from(j['previousMonth']) : const <String, dynamic>{};
    return MonthlyStandingModel(
      hasCircle: true,
      circleName: toStr(j['circleName']),
      monthLabel: toStr(j['monthLabel']),
      rank: j['rank'] == null ? null : toInt(j['rank']),
      studentCount: toInt(j['studentCount']),
      points: toInt(j['points']),
      pointsToNext: toInt(j['pointsToNext']),
      isLeader: toBool(j['isLeader']),
      top: ApiResponseHelper.asMapList(j['top']).map(RankEntry.fromJson).toList(),
      previousStars: ApiResponseHelper.asMapList(prev['stars'])
          .map((s) => RankEntry.fromJson({...s, 'rank': 1}))
          .toList(),
      previousReward: prev['reward'] == null ? null : toStr(prev['reward']),
      starCount: toInt(j['starCount']),
    );
  }
}

/// شهر حلقة واحد في بطاقة المحفّظ.
class CircleMonthModel {
  final String monthStart;
  final String monthLabel;
  final List<RankEntry> stars;
  final List<RankEntry> ranking;
  final int? awardId;
  final int? awardedStudentId;
  final String? reward;

  const CircleMonthModel({
    required this.monthStart,
    required this.monthLabel,
    this.stars = const [],
    this.ranking = const [],
    this.awardId,
    this.awardedStudentId,
    this.reward,
  });

  bool get isAwarded => awardId != null;

  factory CircleMonthModel.fromJson(Map<String, dynamic> j) {
    final award = j['award'] is Map ? Map<String, dynamic>.from(j['award']) : null;
    return CircleMonthModel(
      monthStart: toStr(j['monthStart']),
      monthLabel: toStr(j['monthLabel']),
      stars: ApiResponseHelper.asMapList(j['stars']).map((s) => RankEntry.fromJson({...s, 'rank': 1})).toList(),
      ranking: ApiResponseHelper.asMapList(j['ranking']).map(RankEntry.fromJson).toList(),
      awardId: award == null ? null : toInt(award['id']),
      awardedStudentId: award == null ? null : toInt(award['studentId']),
      reward: award == null ? null : toStr(award['reward']),
    );
  }
}

/// بطاقة حلقة في لوحة المحفّظ (GET /api/circle-stars).
class CircleStarsModel {
  final int circleId;
  final String circleName;
  final int studentCount;
  final CircleMonthModel currentMonth;
  final CircleMonthModel previousMonth;

  const CircleStarsModel({
    required this.circleId,
    required this.circleName,
    required this.studentCount,
    required this.currentMonth,
    required this.previousMonth,
  });

  factory CircleStarsModel.fromJson(Map<String, dynamic> j) => CircleStarsModel(
        circleId: toInt(j['circleId']),
        circleName: toStr(j['circleName']),
        studentCount: toInt(j['studentCount']),
        currentMonth: CircleMonthModel.fromJson(Map<String, dynamic>.from(j['currentMonth'] as Map)),
        previousMonth: CircleMonthModel.fromJson(Map<String, dynamic>.from(j['previousMonth'] as Map)),
      );
}
