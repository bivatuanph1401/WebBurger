DELETE FROM Burgers;
DELETE FROM Categories;
-- Lệnh này để reset ID về 1 cho đẹp
DBCC CHECKIDENT ('Categories', RESEED, 0);
DBCC CHECKIDENT ('Burgers', RESEED, 0);