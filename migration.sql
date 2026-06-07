CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;
CREATE TYPE news_types AS ENUM ('public', 'teacher');
CREATE TYPE roles AS ENUM ('admin', 'manager', 'student', 'teacher');

CREATE TABLE "News" (
    "Id" uuid NOT NULL,
    "Title" character varying(200) NOT NULL,
    "Description" character varying(2000) NOT NULL,
    "Banner" character varying(500),
    "Type" news_types NOT NULL,
    "Created" timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT "PK_News" PRIMARY KEY ("Id")
);

CREATE TABLE "Users" (
    "Id" uuid NOT NULL,
    "Name" character varying(50) NOT NULL,
    "Surname" character varying(50) NOT NULL,
    "Patronymic" character varying(50) NOT NULL,
    "Email" character varying(100) NOT NULL,
    "PhoneNumber" character varying(30),
    "Password" character varying(100) NOT NULL,
    "Role" roles NOT NULL,
    "Disabled" boolean,
    "Created" timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
);

CREATE TABLE "Admins" (
    "Id" uuid NOT NULL,
    CONSTRAINT "PK_Admins" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Admins_Users_Id" FOREIGN KEY ("Id") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Managers" (
    "Id" uuid NOT NULL,
    CONSTRAINT "PK_Managers" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Managers_Users_Id" FOREIGN KEY ("Id") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Session" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "AccessTokenId" uuid NOT NULL,
    "RefreshTokenId" uuid NOT NULL,
    "Refreshed" timestamp with time zone,
    "Expires" timestamp with time zone NOT NULL,
    "Created" timestamp with time zone NOT NULL DEFAULT (now()),
    CONSTRAINT "PK_Session" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Session_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Teachers" (
    "Id" uuid NOT NULL,
    CONSTRAINT "PK_Teachers" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Teachers_Users_Id" FOREIGN KEY ("Id") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Groups" (
    "Id" uuid NOT NULL,
    "Name" character varying(100) NOT NULL,
    "TeacherId" uuid,
    CONSTRAINT "PK_Groups" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Groups_Teachers_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Homeworks" (
    "Id" uuid NOT NULL,
    "Title" character varying(200) NOT NULL,
    "Comment" character varying(1000) NOT NULL,
    "GroupId" uuid NOT NULL,
    "Deadline" timestamp with time zone NOT NULL,
    "File" character varying(500) NOT NULL,
    CONSTRAINT "PK_Homeworks" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Homeworks_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Students" (
    "Id" uuid NOT NULL,
    "GroupId" uuid NOT NULL,
    CONSTRAINT "PK_Students" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Students_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Students_Users_Id" FOREIGN KEY ("Id") REFERENCES "Users" ("Id") ON DELETE CASCADE
);

CREATE TABLE "HomeworkSubmissions" (
    "Id" uuid NOT NULL,
    "HomeworkId" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "File" character varying(500) NOT NULL,
    "Note" character varying(1000),
    "Point" integer,
    CONSTRAINT "PK_HomeworkSubmissions" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_HomeworkSubmissions_Homeworks_HomeworkId" FOREIGN KEY ("HomeworkId") REFERENCES "Homeworks" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_HomeworkSubmissions_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_Groups_TeacherId" ON "Groups" ("TeacherId");

CREATE INDEX "IX_Homeworks_GroupId" ON "Homeworks" ("GroupId");

CREATE INDEX "IX_HomeworkSubmissions_HomeworkId" ON "HomeworkSubmissions" ("HomeworkId");

CREATE INDEX "IX_HomeworkSubmissions_StudentId" ON "HomeworkSubmissions" ("StudentId");

CREATE INDEX "IX_Session_UserId" ON "Session" ("UserId");

CREATE INDEX "IX_Students_GroupId" ON "Students" ("GroupId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251102141124_InitialCreate', '10.0.4');

COMMIT;

START TRANSACTION;
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251109194708_UpdateRoles', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Users" DROP COLUMN "Disabled";

ALTER TABLE "Users" ADD "Disabled" timestamp with time zone;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251110052149_UpdateUserEntity', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Users" DROP COLUMN "Patronymic";

ALTER TABLE "Users" ADD "Patronymic" character varying(50);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251113061000_UpdateEntities', '10.0.4');

COMMIT;

START TRANSACTION;
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251114105433_RenamePatronymicField', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Admins" DROP CONSTRAINT "FK_Admins_Users_Id";

ALTER TABLE "Groups" DROP CONSTRAINT "FK_Groups_Teachers_TeacherId";

ALTER TABLE "HomeworkSubmissions" DROP CONSTRAINT "FK_HomeworkSubmissions_Students_StudentId";

ALTER TABLE "Managers" DROP CONSTRAINT "FK_Managers_Users_Id";

ALTER TABLE "Session" DROP CONSTRAINT "FK_Session_Users_UserId";

ALTER TABLE "Students" DROP CONSTRAINT "FK_Students_Groups_GroupId";

ALTER TABLE "Students" DROP CONSTRAINT "FK_Students_Users_Id";

ALTER TABLE "Teachers" DROP CONSTRAINT "FK_Teachers_Users_Id";

DROP TABLE "Users";

DROP INDEX "IX_Groups_TeacherId";

ALTER TABLE "Session" DROP CONSTRAINT "PK_Session";

ALTER TABLE "Groups" DROP COLUMN "TeacherId";

ALTER TABLE "Session" RENAME TO "Sessions";

ALTER INDEX "IX_Session_UserId" RENAME TO "IX_Sessions_UserId";

ALTER TABLE "Teachers" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';

ALTER TABLE "Teachers" ADD "Disabled" timestamp with time zone;

ALTER TABLE "Teachers" ADD "Email" text NOT NULL DEFAULT '';

ALTER TABLE "Teachers" ADD "Name" text NOT NULL DEFAULT '';

ALTER TABLE "Teachers" ADD "Password" text NOT NULL DEFAULT '';

ALTER TABLE "Teachers" ADD "Patronymic" text;

ALTER TABLE "Teachers" ADD "PhoneNumber" text;

ALTER TABLE "Teachers" ADD "Role" roles NOT NULL DEFAULT 'admin'::roles;

ALTER TABLE "Teachers" ADD "Surname" text NOT NULL DEFAULT '';

ALTER TABLE "Students" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';

ALTER TABLE "Students" ADD "Disabled" timestamp with time zone;

ALTER TABLE "Students" ADD "Email" text NOT NULL DEFAULT '';

ALTER TABLE "Students" ADD "Name" text NOT NULL DEFAULT '';

ALTER TABLE "Students" ADD "Password" text NOT NULL DEFAULT '';

ALTER TABLE "Students" ADD "Patronymic" text;

ALTER TABLE "Students" ADD "PhoneNumber" text;

ALTER TABLE "Students" ADD "Role" roles NOT NULL DEFAULT 'admin'::roles;

ALTER TABLE "Students" ADD "Surname" text NOT NULL DEFAULT '';

ALTER TABLE "News" ALTER COLUMN "Title" TYPE text;

ALTER TABLE "News" ALTER COLUMN "Description" TYPE text;

ALTER TABLE "News" ALTER COLUMN "Created" DROP DEFAULT;

ALTER TABLE "News" ALTER COLUMN "Banner" TYPE text;

ALTER TABLE "Managers" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';

ALTER TABLE "Managers" ADD "Disabled" timestamp with time zone;

ALTER TABLE "Managers" ADD "Email" text NOT NULL DEFAULT '';

ALTER TABLE "Managers" ADD "Name" text NOT NULL DEFAULT '';

ALTER TABLE "Managers" ADD "Password" text NOT NULL DEFAULT '';

ALTER TABLE "Managers" ADD "Patronymic" text;

ALTER TABLE "Managers" ADD "PhoneNumber" text;

ALTER TABLE "Managers" ADD "Role" roles NOT NULL DEFAULT 'admin'::roles;

ALTER TABLE "Managers" ADD "Surname" text NOT NULL DEFAULT '';

ALTER TABLE "HomeworkSubmissions" ALTER COLUMN "Note" TYPE text;

ALTER TABLE "HomeworkSubmissions" ALTER COLUMN "File" TYPE text;

ALTER TABLE "Homeworks" ALTER COLUMN "Title" TYPE text;

ALTER TABLE "Homeworks" ALTER COLUMN "File" TYPE text;

ALTER TABLE "Homeworks" ALTER COLUMN "Comment" TYPE text;

ALTER TABLE "Groups" ALTER COLUMN "Name" TYPE text;

ALTER TABLE "Admins" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';

ALTER TABLE "Admins" ADD "Disabled" timestamp with time zone;

ALTER TABLE "Admins" ADD "Email" text NOT NULL DEFAULT '';

ALTER TABLE "Admins" ADD "Name" text NOT NULL DEFAULT '';

ALTER TABLE "Admins" ADD "Password" text NOT NULL DEFAULT '';

ALTER TABLE "Admins" ADD "Patronymic" text;

ALTER TABLE "Admins" ADD "PhoneNumber" text;

ALTER TABLE "Admins" ADD "Role" roles NOT NULL DEFAULT 'admin'::roles;

ALTER TABLE "Admins" ADD "Surname" text NOT NULL DEFAULT '';

ALTER TABLE "Sessions" ALTER COLUMN "Created" DROP DEFAULT;

ALTER TABLE "Sessions" ADD "UserId1" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

ALTER TABLE "Sessions" ADD CONSTRAINT "PK_Sessions" PRIMARY KEY ("Id");

CREATE TABLE "TeacherGroups" (
    "TeacherId" uuid NOT NULL,
    "GroupId" uuid NOT NULL,
    CONSTRAINT "PK_TeacherGroups" PRIMARY KEY ("TeacherId", "GroupId"),
    CONSTRAINT "FK_TeacherGroups_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_TeacherGroups_Teachers_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Teachers" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_Teachers_Email" ON "Teachers" ("Email");

CREATE UNIQUE INDEX "IX_Students_Email" ON "Students" ("Email");

CREATE UNIQUE INDEX "IX_Managers_Email" ON "Managers" ("Email");

CREATE UNIQUE INDEX "IX_Admins_Email" ON "Admins" ("Email");

CREATE INDEX "IX_Sessions_Expires" ON "Sessions" ("Expires");

CREATE INDEX "IX_Sessions_UserId1" ON "Sessions" ("UserId1");

CREATE INDEX "IX_TeacherGroups_GroupId" ON "TeacherGroups" ("GroupId");

ALTER TABLE "HomeworkSubmissions" ADD CONSTRAINT "FK_HomeworkSubmissions_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE CASCADE;

ALTER TABLE "Students" ADD CONSTRAINT "FK_Students_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE RESTRICT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251222190840_UpdateEntities2', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "HomeworkSubmissions" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';

ALTER TABLE "Homeworks" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';

ALTER TABLE "Groups" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251224105056_FixSessionAndGroups', '10.0.4');

COMMIT;

START TRANSACTION;
CREATE TABLE "GroupScheduleRules" (
    "Id" uuid NOT NULL,
    "GroupId" uuid NOT NULL,
    "DayOfWeek" integer NOT NULL,
    "StartTime" interval NOT NULL,
    "Duration" interval NOT NULL,
    "RoomId" uuid NOT NULL,
    "MainTeacherId" uuid NOT NULL,
    "ValidFrom" date NOT NULL,
    "ValidTo" date,
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_GroupScheduleRules" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_GroupScheduleRules_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_GroupScheduleRules_Teachers_MainTeacherId" FOREIGN KEY ("MainTeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Lessons" (
    "Id" uuid NOT NULL,
    "GroupId" uuid NOT NULL,
    "Date" date NOT NULL,
    "StartTime" interval NOT NULL,
    "Duration" interval NOT NULL,
    "RoomId" uuid NOT NULL,
    "MainTeacherId" uuid NOT NULL,
    "SubstituteTeacherId" uuid,
    "ScheduleRuleId" uuid,
    "IsCancelled" boolean NOT NULL,
    "Note" text,
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Lessons" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Lessons_GroupScheduleRules_ScheduleRuleId" FOREIGN KEY ("ScheduleRuleId") REFERENCES "GroupScheduleRules" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_Lessons_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Lessons_Teachers_MainTeacherId" FOREIGN KEY ("MainTeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Lessons_Teachers_SubstituteTeacherId" FOREIGN KEY ("SubstituteTeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_GroupScheduleRules_GroupId_DayOfWeek" ON "GroupScheduleRules" ("GroupId", "DayOfWeek");

CREATE INDEX "IX_GroupScheduleRules_MainTeacherId_DayOfWeek" ON "GroupScheduleRules" ("MainTeacherId", "DayOfWeek");

CREATE INDEX "IX_GroupScheduleRules_RoomId_DayOfWeek" ON "GroupScheduleRules" ("RoomId", "DayOfWeek");

CREATE INDEX "IX_GroupScheduleRules_ValidFrom_ValidTo" ON "GroupScheduleRules" ("ValidFrom", "ValidTo");

CREATE INDEX "IX_Lessons_Date_GroupId" ON "Lessons" ("Date", "GroupId");

CREATE INDEX "IX_Lessons_Date_MainTeacherId" ON "Lessons" ("Date", "MainTeacherId");

CREATE INDEX "IX_Lessons_Date_RoomId" ON "Lessons" ("Date", "RoomId");

CREATE INDEX "IX_Lessons_Date_SubstituteTeacherId" ON "Lessons" ("Date", "SubstituteTeacherId");

CREATE INDEX "IX_Lessons_GroupId" ON "Lessons" ("GroupId");

CREATE INDEX "IX_Lessons_MainTeacherId" ON "Lessons" ("MainTeacherId");

CREATE INDEX "IX_Lessons_ScheduleRuleId" ON "Lessons" ("ScheduleRuleId");

CREATE INDEX "IX_Lessons_SubstituteTeacherId" ON "Lessons" ("SubstituteTeacherId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251225071548_AddGroupScheduleAndLesson', '10.0.4');

COMMIT;

START TRANSACTION;
DROP INDEX "IX_Sessions_UserId1";

ALTER TABLE "Sessions" DROP COLUMN "UserId1";

ALTER TABLE "Groups" ALTER COLUMN "Name" TYPE character varying(200);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251228135024_FixSessionAndScheduleModel', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Lessons" DROP COLUMN "RoomId";

ALTER TABLE "GroupScheduleRules" DROP COLUMN "RoomId";

CREATE TABLE "Rooms" (
    "Id" integer GENERATED BY DEFAULT AS IDENTITY,
    "Name" character varying(100) NOT NULL,
    "IsAvailable" boolean NOT NULL,
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Rooms" PRIMARY KEY ("Id")
);

ALTER TABLE "Lessons" ADD "RoomId" integer NOT NULL DEFAULT 0;

ALTER TABLE "GroupScheduleRules" ADD "RoomId" integer NOT NULL DEFAULT 0;

CREATE INDEX "IX_Lessons_RoomId" ON "Lessons" ("RoomId");

ALTER TABLE "GroupScheduleRules" ADD CONSTRAINT "FK_GroupScheduleRules_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE RESTRICT;

ALTER TABLE "Lessons" ADD CONSTRAINT "FK_Lessons_Rooms_RoomId" FOREIGN KEY ("RoomId") REFERENCES "Rooms" ("Id") ON DELETE RESTRICT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251228171353_ChangeRoomIdToInt', '10.0.4');

COMMIT;

START TRANSACTION;
UPDATE "GroupScheduleRules" SET "ValidTo" = DATE '-infinity' WHERE "ValidTo" IS NULL;
ALTER TABLE "GroupScheduleRules" ALTER COLUMN "ValidTo" SET NOT NULL;
ALTER TABLE "GroupScheduleRules" ALTER COLUMN "ValidTo" SET DEFAULT DATE '-infinity';

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260121095934_MakeValidToRequired', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "HomeworkSubmissions" ADD "GradedAt" timestamp with time zone;

ALTER TABLE "HomeworkSubmissions" ADD "GradedByTeacherId" uuid;

ALTER TABLE "HomeworkSubmissions" ADD "Modified" timestamp with time zone;

ALTER TABLE "HomeworkSubmissions" ADD "RejectedAt" timestamp with time zone;

ALTER TABLE "HomeworkSubmissions" ADD "RejectionReason" text;

ALTER TABLE "HomeworkSubmissions" ADD "Status" integer NOT NULL DEFAULT 0;

ALTER TABLE "HomeworkSubmissions" ADD "TeacherNote" text;

ALTER TABLE "Homeworks" ALTER COLUMN "Comment" DROP NOT NULL;

ALTER TABLE "Homeworks" ADD "CreatedByTeacherId" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

ALTER TABLE "Homeworks" ADD "LessonId" uuid;

ALTER TABLE "Homeworks" ADD "Modified" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';

CREATE INDEX "IX_HomeworkSubmissions_GradedByTeacherId" ON "HomeworkSubmissions" ("GradedByTeacherId");

CREATE INDEX "IX_Homeworks_CreatedByTeacherId" ON "Homeworks" ("CreatedByTeacherId");

CREATE INDEX "IX_Homeworks_LessonId" ON "Homeworks" ("LessonId");

ALTER TABLE "Homeworks" ADD CONSTRAINT "FK_Homeworks_Lessons_LessonId" FOREIGN KEY ("LessonId") REFERENCES "Lessons" ("Id");

ALTER TABLE "Homeworks" ADD CONSTRAINT "FK_Homeworks_Teachers_CreatedByTeacherId" FOREIGN KEY ("CreatedByTeacherId") REFERENCES "Teachers" ("Id") ON DELETE CASCADE;

ALTER TABLE "HomeworkSubmissions" ADD CONSTRAINT "FK_HomeworkSubmissions_Teachers_GradedByTeacherId" FOREIGN KEY ("GradedByTeacherId") REFERENCES "Teachers" ("Id");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260121193716_UpdateHomeworkEntity', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Teachers" ADD "PhotoUrl" text;

ALTER TABLE "Students" ADD "PhotoUrl" text;

ALTER TABLE "Managers" ADD "PhotoUrl" text;

ALTER TABLE "Admins" ADD "PhotoUrl" text;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260128093119_AddPhotoUrlToUser', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Lessons" ADD "Topic" text;

CREATE TABLE "LessonAttendances" (
    "LessonId" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "Status" integer NOT NULL,
    "Mark" integer,
    "Note" character varying(1000),
    CONSTRAINT "PK_LessonAttendances" PRIMARY KEY ("LessonId", "StudentId"),
    CONSTRAINT "FK_LessonAttendances_Lessons_LessonId" FOREIGN KEY ("LessonId") REFERENCES "Lessons" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_LessonAttendances_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_LessonAttendances_LessonId" ON "LessonAttendances" ("LessonId");

CREATE INDEX "IX_LessonAttendances_StudentId" ON "LessonAttendances" ("StudentId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260406120219_AddLessonAttendance', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Teachers" ALTER COLUMN "Surname" TYPE character varying(50);

ALTER TABLE "Teachers" ALTER COLUMN "PhoneNumber" TYPE character varying(30);

ALTER TABLE "Teachers" ALTER COLUMN "Patronymic" TYPE character varying(50);

ALTER TABLE "Teachers" ALTER COLUMN "Password" TYPE character varying(100);

ALTER TABLE "Teachers" ALTER COLUMN "Name" TYPE character varying(50);

ALTER TABLE "Teachers" ALTER COLUMN "Email" TYPE character varying(100);

ALTER TABLE "Teachers" ALTER COLUMN "Created" SET DEFAULT (now());

ALTER TABLE "Students" ALTER COLUMN "Surname" TYPE character varying(50);

ALTER TABLE "Students" ALTER COLUMN "PhoneNumber" TYPE character varying(30);

ALTER TABLE "Students" ALTER COLUMN "Patronymic" TYPE character varying(50);

ALTER TABLE "Students" ALTER COLUMN "Password" TYPE character varying(100);

ALTER TABLE "Students" ALTER COLUMN "Name" TYPE character varying(50);

ALTER TABLE "Students" ALTER COLUMN "Email" TYPE character varying(100);

ALTER TABLE "Students" ALTER COLUMN "Created" SET DEFAULT (now());

ALTER TABLE "News" ALTER COLUMN "Title" TYPE character varying(200);

ALTER TABLE "News" ALTER COLUMN "Description" TYPE character varying(2000);

ALTER TABLE "News" ALTER COLUMN "Created" SET DEFAULT (now());

ALTER TABLE "News" ALTER COLUMN "Banner" TYPE character varying(500);

ALTER TABLE "Managers" ALTER COLUMN "Surname" TYPE character varying(50);

ALTER TABLE "Managers" ALTER COLUMN "PhoneNumber" TYPE character varying(30);

ALTER TABLE "Managers" ALTER COLUMN "Patronymic" TYPE character varying(50);

ALTER TABLE "Managers" ALTER COLUMN "Password" TYPE character varying(100);

ALTER TABLE "Managers" ALTER COLUMN "Name" TYPE character varying(50);

ALTER TABLE "Managers" ALTER COLUMN "Email" TYPE character varying(100);

ALTER TABLE "Managers" ALTER COLUMN "Created" SET DEFAULT (now());

ALTER TABLE "HomeworkSubmissions" ALTER COLUMN "Note" TYPE character varying(1000);

ALTER TABLE "HomeworkSubmissions" ALTER COLUMN "File" TYPE character varying(500);

ALTER TABLE "Homeworks" ALTER COLUMN "Title" TYPE character varying(200);

ALTER TABLE "Homeworks" ALTER COLUMN "File" TYPE character varying(500);

ALTER TABLE "Homeworks" ALTER COLUMN "Comment" TYPE character varying(1000);

ALTER TABLE "Admins" ALTER COLUMN "Surname" TYPE character varying(50);

ALTER TABLE "Admins" ALTER COLUMN "PhoneNumber" TYPE character varying(30);

ALTER TABLE "Admins" ALTER COLUMN "Patronymic" TYPE character varying(50);

ALTER TABLE "Admins" ALTER COLUMN "Password" TYPE character varying(100);

ALTER TABLE "Admins" ALTER COLUMN "Name" TYPE character varying(50);

ALTER TABLE "Admins" ALTER COLUMN "Email" TYPE character varying(100);

ALTER TABLE "Admins" ALTER COLUMN "Created" SET DEFAULT (now());

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260407123942_RefactorDbConstraints', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Students" ALTER COLUMN "GroupId" DROP NOT NULL;

ALTER TABLE "Students" ADD "GraduatedAt" timestamp with time zone;

ALTER TABLE "Groups" ADD "IsDefault" boolean NOT NULL DEFAULT FALSE;

ALTER TABLE "Groups" ADD "MaxStudent" integer NOT NULL DEFAULT 30;

CREATE TABLE "Exams" (
    "Id" uuid NOT NULL,
    "Title" character varying(200) NOT NULL,
    "GroupId" uuid NOT NULL,
    "Deadline" timestamp with time zone NOT NULL,
    "CreatedByUserId" uuid NOT NULL,
    "ExamProjectGuidePath" character varying(500),
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Exams" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Exams_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE CASCADE
);

CREATE TABLE "ExamSubmissions" (
    "Id" uuid NOT NULL,
    "ExamId" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "FilePath" character varying(500) NOT NULL,
    "Note" character varying(1000),
    "SubmittedAt" timestamp with time zone NOT NULL,
    "Grade" integer,
    "TeacherNote" character varying(1000),
    "GradedByTeacherId" uuid,
    "GradedAt" timestamp with time zone,
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_ExamSubmissions" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ExamSubmissions_Exams_ExamId" FOREIGN KEY ("ExamId") REFERENCES "Exams" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_ExamSubmissions_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_ExamSubmissions_Teachers_GradedByTeacherId" FOREIGN KEY ("GradedByTeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_Groups_IsDefault" ON "Groups" ("IsDefault") WHERE "IsDefault" = TRUE;

CREATE INDEX "IX_Exams_GroupId" ON "Exams" ("GroupId");

CREATE INDEX "IX_ExamSubmissions_ExamId" ON "ExamSubmissions" ("ExamId");

CREATE INDEX "IX_ExamSubmissions_GradedByTeacherId" ON "ExamSubmissions" ("GradedByTeacherId");

CREATE INDEX "IX_ExamSubmissions_StudentId" ON "ExamSubmissions" ("StudentId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260411131308_AddGroupExamTranscriptFeatures', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Sessions" ALTER COLUMN "Created" SET DEFAULT (now());

ALTER TABLE "Rooms" ALTER COLUMN "IsAvailable" SET DEFAULT TRUE;

ALTER TABLE "Rooms" ALTER COLUMN "Created" SET DEFAULT (now());

ALTER TABLE "Lessons" ALTER COLUMN "IsCancelled" SET DEFAULT FALSE;

ALTER TABLE "Lessons" ALTER COLUMN "Created" SET DEFAULT (now());

ALTER TABLE "HomeworkSubmissions" ALTER COLUMN "Status" SET DEFAULT 0;

ALTER TABLE "Homeworks" ALTER COLUMN "Created" SET DEFAULT (now());

ALTER TABLE "GroupScheduleRules" ALTER COLUMN "Created" SET DEFAULT (now());

ALTER TABLE "Groups" ALTER COLUMN "IsDefault" SET DEFAULT FALSE;

ALTER TABLE "ExamSubmissions" ALTER COLUMN "Created" SET DEFAULT (now());

ALTER TABLE "Exams" ALTER COLUMN "Created" SET DEFAULT (now());

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260411134457_RefactorEntityConstructorsAndDefaults', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Exams" ADD "ExamProjectGuideContentType" character varying(128);

ALTER TABLE "Exams" ADD "ExamProjectGuideOriginalFileName" character varying(260);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260412071404_AddExamGuideMetadata', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Lessons" ADD "SubstituteTeacherName" character varying(200);

UPDATE "Lessons" AS l
SET "SubstituteTeacherName" = LEFT(TRIM(CONCAT_WS(' ', t."Name", t."Surname")), 200)
FROM "Teachers" AS t
WHERE l."SubstituteTeacherId" IS NOT NULL
  AND l."SubstituteTeacherId" = t."Id";

ALTER TABLE "Lessons" DROP CONSTRAINT "FK_Lessons_Teachers_SubstituteTeacherId";

DROP INDEX "IX_Lessons_Date_SubstituteTeacherId";

DROP INDEX "IX_Lessons_SubstituteTeacherId";

ALTER TABLE "Lessons" DROP COLUMN "SubstituteTeacherId";

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260412101750_ReplaceSubstituteTeacherIdWithName', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Lessons" DROP COLUMN "SubstituteTeacherName";

ALTER TABLE "Lessons" ADD "SubstituteTeacherId" uuid;

CREATE INDEX "IX_Lessons_Date_SubstituteTeacherId" ON "Lessons" ("Date", "SubstituteTeacherId");

CREATE INDEX "IX_Lessons_SubstituteTeacherId" ON "Lessons" ("SubstituteTeacherId");

ALTER TABLE "Lessons" ADD CONSTRAINT "FK_Lessons_Teachers_SubstituteTeacherId" FOREIGN KEY ("SubstituteTeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260412105042_RevertToSubstituteTeacherIdAndWorkflow', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "LessonAttendances" ADD "Created" timestamp with time zone NOT NULL DEFAULT TIMESTAMPTZ '-infinity';

ALTER TABLE "Homeworks" ADD "Banner" character varying(500);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260501120320_AddHomeworkBanner', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Students" ADD "GroupEnrolledAt" date;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260509170544_AddGroupEnrolledAtToStudent', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "HomeworkSubmissions" DROP CONSTRAINT "FK_HomeworkSubmissions_Teachers_GradedByTeacherId";

ALTER TABLE "Students" DROP CONSTRAINT "FK_Students_Groups_GroupId";

ALTER TABLE "Teachers" ALTER COLUMN "PhotoUrl" TYPE character varying(500);

ALTER TABLE "Students" ALTER COLUMN "PhotoUrl" TYPE character varying(500);

ALTER TABLE "Managers" ALTER COLUMN "PhotoUrl" TYPE character varying(500);

ALTER TABLE "Admins" ALTER COLUMN "PhotoUrl" TYPE character varying(500);

ALTER TABLE "HomeworkSubmissions" ADD CONSTRAINT "FK_HomeworkSubmissions_Teachers_GradedByTeacherId" FOREIGN KEY ("GradedByTeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT;

ALTER TABLE "Students" ADD CONSTRAINT "FK_Students_Groups_GroupId" FOREIGN KEY ("GroupId") REFERENCES "Groups" ("Id") ON DELETE SET NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260510065046_FixDbConfigurations', '10.0.4');

COMMIT;

START TRANSACTION;
CREATE TABLE "SupportTickets" (
    "Id" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "Title" character varying(200) NOT NULL,
    "InitialMessage" character varying(2000) NOT NULL,
    "Category" character varying(50) NOT NULL,
    "Status" character varying(20) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "ResolvedAt" timestamp with time zone,
    CONSTRAINT "PK_SupportTickets" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_SupportTickets_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "SupportMessages" (
    "Id" uuid NOT NULL,
    "TicketId" uuid NOT NULL,
    "SenderId" uuid NOT NULL,
    "SenderName" character varying(150) NOT NULL,
    "Content" character varying(2000) NOT NULL,
    "SentAt" timestamp with time zone NOT NULL DEFAULT (now()),
    "IsFromStaff" boolean NOT NULL,
    CONSTRAINT "PK_SupportMessages" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_SupportMessages_SupportTickets_TicketId" FOREIGN KEY ("TicketId") REFERENCES "SupportTickets" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_SupportMessages_TicketId" ON "SupportMessages" ("TicketId");

CREATE INDEX "IX_SupportTickets_Category" ON "SupportTickets" ("Category");

CREATE INDEX "IX_SupportTickets_Status" ON "SupportTickets" ("Status");

CREATE INDEX "IX_SupportTickets_StudentId" ON "SupportTickets" ("StudentId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260511150019_AddSupportFeature', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "SupportTickets" DROP CONSTRAINT "FK_SupportTickets_Students_StudentId";

ALTER TABLE "SupportTickets" RENAME COLUMN "StudentId" TO "CreatorId";

ALTER INDEX "IX_SupportTickets_StudentId" RENAME TO "IX_SupportTickets_CreatorId";

ALTER TABLE "SupportTickets" ADD "CreatorName" character varying(150) NOT NULL DEFAULT '';

ALTER TABLE "SupportTickets" ADD "CreatorRole" character varying(20) NOT NULL DEFAULT '';

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260511153225_AddCreatorToSupportTicket', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Groups" ADD "FacultyId" uuid;

CREATE TABLE "Faculties" (
    "Id" uuid NOT NULL,
    "Name" character varying(200) NOT NULL,
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Faculties" PRIMARY KEY ("Id")
);

CREATE INDEX "IX_Groups_FacultyId" ON "Groups" ("FacultyId");

ALTER TABLE "Groups" ADD CONSTRAINT "FK_Groups_Faculties_FacultyId" FOREIGN KEY ("FacultyId") REFERENCES "Faculties" ("Id") ON DELETE SET NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260515064254_AddFacultyEntity', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Students" ADD "IsFrozen" boolean NOT NULL DEFAULT FALSE;

CREATE TABLE "PaymentSchedules" (
    "Id" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "Description" character varying(500),
    "CreatedById" uuid NOT NULL,
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_PaymentSchedules" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PaymentSchedules_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE CASCADE
);

CREATE TABLE "PaymentInstallments" (
    "Id" uuid NOT NULL,
    "PaymentScheduleId" uuid NOT NULL,
    "DueDate" date NOT NULL,
    "Amount" numeric(18,2) NOT NULL,
    "Label" character varying(200),
    "PaidAt" timestamp with time zone,
    "StripeSessionId" character varying(300),
    "ReminderSentWeek" boolean NOT NULL DEFAULT FALSE,
    "ReminderSentDay" boolean NOT NULL DEFAULT FALSE,
    "OverdueReminderSentAt" timestamp with time zone,
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_PaymentInstallments" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PaymentInstallments_PaymentSchedules_PaymentScheduleId" FOREIGN KEY ("PaymentScheduleId") REFERENCES "PaymentSchedules" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_PaymentSchedules_StudentId" ON "PaymentSchedules" ("StudentId");

CREATE INDEX "IX_PaymentSchedules_CreatedById" ON "PaymentSchedules" ("CreatedById");

CREATE INDEX "IX_PaymentInstallments_PaymentScheduleId" ON "PaymentInstallments" ("PaymentScheduleId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260519000000_AddPaymentSystem', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Students" ADD COLUMN IF NOT EXISTS "IsFrozen" boolean NOT NULL DEFAULT false;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260520000001_AddIsFrozenToStudent', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "PaymentSchedules" ADD "BaseCoursePrice" numeric(18,2);

ALTER TABLE "PaymentSchedules" ADD "CouponCode" character varying(100);

ALTER TABLE "PaymentSchedules" ADD "CouponDiscountPct" numeric(5,2);

ALTER TABLE "PaymentSchedules" ADD "PaymentPlanTypeId" uuid;

CREATE TABLE "Coupons" (
    "Id" uuid NOT NULL,
    "Code" character varying(100) NOT NULL,
    "DiscountPercentage" numeric(5,2) NOT NULL,
    "MaxUsages" integer,
    "CurrentUsages" integer NOT NULL DEFAULT 0,
    "ValidFrom" timestamp with time zone,
    "ValidTo" timestamp with time zone,
    "IsActive" boolean NOT NULL DEFAULT TRUE,
    "Description" character varying(500),
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Coupons" PRIMARY KEY ("Id")
);

CREATE TABLE "PaymentPlanTypes" (
    "Id" uuid NOT NULL,
    "Name" character varying(200) NOT NULL,
    "Strategy" integer NOT NULL,
    "DiscountPercentage" numeric(5,2) NOT NULL,
    "Description" character varying(500),
    "IsActive" boolean NOT NULL DEFAULT TRUE,
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_PaymentPlanTypes" PRIMARY KEY ("Id")
);

CREATE INDEX "IX_PaymentSchedules_PaymentPlanTypeId" ON "PaymentSchedules" ("PaymentPlanTypeId");

CREATE UNIQUE INDEX "IX_Coupons_Code" ON "Coupons" ("Code");

ALTER TABLE "PaymentSchedules" ADD CONSTRAINT "FK_PaymentSchedules_PaymentPlanTypes_PaymentPlanTypeId" FOREIGN KEY ("PaymentPlanTypeId") REFERENCES "PaymentPlanTypes" ("Id") ON DELETE SET NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260521052941_AddPaymentPlanTypesAndCoupons', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "PaymentPlanTypes" RENAME COLUMN "Strategy" TO "TotalDurationMonths";

ALTER TABLE "PaymentPlanTypes" ADD "IntervalMonths" integer NOT NULL DEFAULT 0;

ALTER TABLE "Faculties" ADD "BasePrice" numeric(18,2);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260521083935_RefactorPaymentPlanStrategy', '10.0.4');

COMMIT;

START TRANSACTION;
ALTER TABLE "Students" ADD "IsOnAcademicLeave" boolean NOT NULL DEFAULT FALSE;

CREATE TABLE "AcademicLeaves" (
    "Id" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "StartDate" date NOT NULL,
    "EndDate" date,
    "Reason" character varying(500),
    "CreatedById" uuid NOT NULL,
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_AcademicLeaves" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AcademicLeaves_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_AcademicLeaves_CreatedById" ON "AcademicLeaves" ("CreatedById");

CREATE INDEX "IX_AcademicLeaves_StudentId" ON "AcademicLeaves" ("StudentId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260522170347_AddAcademicLeave', '10.0.4');

COMMIT;

START TRANSACTION;
CREATE TABLE "StudentComments" (
    "Id" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "TeacherId" uuid NOT NULL,
    "Content" character varying(1000) NOT NULL,
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_StudentComments" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_StudentComments_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_StudentComments_Teachers_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "TeacherReviews" (
    "Id" uuid NOT NULL,
    "TeacherId" uuid NOT NULL,
    "StudentId" uuid NOT NULL,
    "LessonId" uuid NOT NULL,
    "Stars" integer NOT NULL,
    "Comment" character varying(500),
    "Created" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_TeacherReviews" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_TeacherReviews_Lessons_LessonId" FOREIGN KEY ("LessonId") REFERENCES "Lessons" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_TeacherReviews_Students_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Students" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_TeacherReviews_Teachers_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Teachers" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_StudentComments_StudentId" ON "StudentComments" ("StudentId");

CREATE INDEX "IX_StudentComments_TeacherId" ON "StudentComments" ("TeacherId");

CREATE INDEX "IX_TeacherReviews_LessonId" ON "TeacherReviews" ("LessonId");

CREATE UNIQUE INDEX "IX_TeacherReviews_StudentId_LessonId" ON "TeacherReviews" ("StudentId", "LessonId");

CREATE INDEX "IX_TeacherReviews_TeacherId" ON "TeacherReviews" ("TeacherId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260524071820_AddStudentCommentsAndTeacherReviews', '10.0.4');

COMMIT;

START TRANSACTION;
DROP INDEX "IX_Lessons_Date_GroupId";

DROP INDEX "IX_HomeworkSubmissions_HomeworkId";

DROP INDEX "IX_ExamSubmissions_ExamId";

CREATE INDEX "IX_Teachers_Created" ON "Teachers" ("Created");

CREATE INDEX "IX_Students_Created" ON "Students" ("Created");

CREATE INDEX "IX_Students_GraduatedAt" ON "Students" ("GraduatedAt");

CREATE INDEX "IX_Students_GroupId_Active" ON "Students" ("GroupId", "GraduatedAt") WHERE "GraduatedAt" IS NULL AND "Disabled" IS NULL;

CREATE INDEX "IX_PaymentInstallments_DueDate_Unpaid" ON "PaymentInstallments" ("DueDate", "PaidAt") WHERE "PaidAt" IS NULL;

CREATE INDEX "IX_PaymentInstallments_OverdueReminderSentAt" ON "PaymentInstallments" ("OverdueReminderSentAt");

CREATE INDEX "IX_Managers_Created" ON "Managers" ("Created");

CREATE INDEX "IX_Lessons_Date_GroupId_IsCancelled" ON "Lessons" ("Date", "GroupId", "IsCancelled");

CREATE INDEX "IX_HomeworkSubmissions_HomeworkId_Status" ON "HomeworkSubmissions" ("HomeworkId", "Status");

CREATE INDEX "IX_Groups_Created" ON "Groups" ("Created");

CREATE INDEX "IX_ExamSubmissions_ExamId_Grade" ON "ExamSubmissions" ("ExamId", "Grade");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260607114501_AddPerformanceIndexes', '10.0.4');

COMMIT;

START TRANSACTION;
CREATE UNIQUE INDEX "UX_HomeworkSubmissions_HomeworkId_StudentId" ON "HomeworkSubmissions" ("HomeworkId", "StudentId");

CREATE UNIQUE INDEX "UX_ExamSubmissions_ExamId_StudentId" ON "ExamSubmissions" ("ExamId", "StudentId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20260607123117_AddSubmissionUniqueConstraints', '10.0.4');

COMMIT;

