USE [TodoListDb];
BEGIN TRAN;

-- 1) ნახე რომ სწორ ჩანაწერებს შეეხები
SELECT TOP (50) Id, Title, AssigneeUserId
FROM dbo.Tasks
WHERE AssigneeUserId IS NULL;

-- 2) დაააპდეითე null-ები demo-ზე
UPDATE dbo.Tasks
SET AssigneeUserId = N'demo'
WHERE AssigneeUserId IS NULL;

-- 3) შეამოწმე რეზულტატი
SELECT COUNT(*) AS DemoCount
FROM dbo.Tasks
WHERE AssigneeUserId = N'demo';

-- თუ ყველაფერი სწორია:
COMMIT;
-- თუ რამე არ მოგწონს:
-- ROLLBACK;
