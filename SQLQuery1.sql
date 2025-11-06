-- (სურვილისამებრ) ჯერ გაასუფთავე:
DELETE FROM [dbo].[Tasks];
DBCC CHECKIDENT ('Tasks', RESEED, 0);
DELETE FROM [dbo].[TodoLists];
DBCC CHECKIDENT ('TodoLists', RESEED, 0);

-- შემდეგ ჩააგდე საწყისი ლისტები
INSERT INTO [dbo].[TodoLists] ([Title],[Description],[CreatedUtc]) VALUES
(N'My List', N'demo', SYSUTCDATETIME()),
(N'Personal', N'', SYSUTCDATETIME());
