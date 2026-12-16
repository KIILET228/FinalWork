
IF DB_ID(N'ChudoObuv') IS NULL
BEGIN
    CREATE DATABASE [ChudoObuv];
END
GO

USE [ChudoObuv];
GO

IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID(N'dbo.Orders', N'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID(N'dbo.StockItems', N'U') IS NOT NULL DROP TABLE dbo.StockItems;
IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID(N'dbo.Subcategories', N'U') IS NOT NULL DROP TABLE dbo.Subcategories;
IF OBJECT_ID(N'dbo.Categories', N'U') IS NOT NULL DROP TABLE dbo.Categories;
IF OBJECT_ID(N'dbo.Sizes', N'U') IS NOT NULL DROP TABLE dbo.Sizes;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.Roles', N'U') IS NOT NULL DROP TABLE dbo.Roles;
GO

CREATE TABLE dbo.Roles (
    RoleId   INT IDENTITY(1,1) NOT NULL,
    RoleName NVARCHAR(50)      NOT NULL,
    CONSTRAINT PK_Roles PRIMARY KEY (RoleId),
    CONSTRAINT UQ_Roles_RoleName UNIQUE (RoleName)
);
GO

CREATE TABLE dbo.Users (
    UserId     INT IDENTITY(1,1) NOT NULL,
    LastName   NVARCHAR(100)     NOT NULL,
    FirstName  NVARCHAR(100)     NOT NULL,
    MiddleName NVARCHAR(100)     NULL,
    Login      NVARCHAR(50)      NOT NULL,
    RoleId     INT               NOT NULL,
    CONSTRAINT PK_Users PRIMARY KEY (UserId),
    CONSTRAINT UQ_Users_Login UNIQUE (Login),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles (RoleId),
    CONSTRAINT CK_Users_Login_NotBlank CHECK (LEN(LTRIM(RTRIM(Login))) > 0)
);
GO

CREATE TABLE dbo.Categories (
    CategoryId   INT IDENTITY(1,1) NOT NULL,
    CategoryName NVARCHAR(100)     NOT NULL,
    CONSTRAINT PK_Categories PRIMARY KEY (CategoryId),
    CONSTRAINT UQ_Categories_CategoryName UNIQUE (CategoryName)
);
GO

CREATE TABLE dbo.Subcategories (
    SubcategoryId   INT IDENTITY(1,1) NOT NULL,
    SubcategoryName NVARCHAR(100)     NOT NULL,
    CategoryId      INT               NOT NULL,
    CONSTRAINT PK_Subcategories PRIMARY KEY (SubcategoryId),
    CONSTRAINT UQ_Subcategories_Category_Name UNIQUE (CategoryId, SubcategoryName),
    CONSTRAINT FK_Subcategories_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories (CategoryId)
);
GO

CREATE TABLE dbo.Products (
    ProductId     INT IDENTITY(1,1) NOT NULL,
    Name          NVARCHAR(200)     NOT NULL,
    SubcategoryId INT               NOT NULL,
    Manufacturer  NVARCHAR(100)     NOT NULL,
    Description   NVARCHAR(1000)    NULL,
    Composition   NVARCHAR(1000)    NULL,
    Price         DECIMAL(12,2)     NOT NULL,
    ImageFileName NVARCHAR(255)     NULL,
    CONSTRAINT PK_Products PRIMARY KEY (ProductId),
    CONSTRAINT UQ_Products_Name_Manufacturer UNIQUE (Name, Manufacturer),
    CONSTRAINT FK_Products_Subcategories FOREIGN KEY (SubcategoryId) REFERENCES dbo.Subcategories (SubcategoryId),
    CONSTRAINT CK_Products_Price CHECK (Price >= 0)
);
GO

CREATE TABLE dbo.Sizes (
    SizeId    INT IDENTITY(1,1) NOT NULL,
    SizeValue DECIMAL(4,1)      NOT NULL,
    CONSTRAINT PK_Sizes PRIMARY KEY (SizeId),
    CONSTRAINT UQ_Sizes_SizeValue UNIQUE (SizeValue),
    CONSTRAINT CK_Sizes_SizeValue CHECK (SizeValue > 0)
);
GO

CREATE TABLE dbo.StockItems (
    StockItemId INT IDENTITY(1,1) NOT NULL,
    ProductId   INT               NOT NULL,
    SizeId      INT               NOT NULL,
    Quantity    INT               NOT NULL,
    CONSTRAINT PK_StockItems PRIMARY KEY (StockItemId),
    CONSTRAINT UQ_StockItems_Product_Size UNIQUE (ProductId, SizeId),
    CONSTRAINT FK_StockItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products (ProductId) ON DELETE CASCADE,
    CONSTRAINT FK_StockItems_Sizes FOREIGN KEY (SizeId) REFERENCES dbo.Sizes (SizeId),
    CONSTRAINT CK_StockItems_Quantity CHECK (Quantity >= 0)
);
GO

CREATE TABLE dbo.Orders (
    OrderId    INT IDENTITY(1,1) NOT NULL,
    OrderDate  DATETIME2(0)      NOT NULL CONSTRAINT DF_Orders_OrderDate DEFAULT (SYSDATETIME()),
    CustomerId INT               NOT NULL,
    CONSTRAINT PK_Orders PRIMARY KEY (OrderId),
    CONSTRAINT FK_Orders_Users FOREIGN KEY (CustomerId) REFERENCES dbo.Users (UserId)
);
GO

CREATE TABLE dbo.OrderItems (
    OrderItemId INT IDENTITY(1,1) NOT NULL,
    OrderId     INT               NOT NULL,
    ProductId   INT               NOT NULL,
    SizeId      INT               NOT NULL,
    Quantity    INT               NOT NULL,
    UnitPrice   DECIMAL(12,2)     NOT NULL,
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderItemId),
    CONSTRAINT UQ_OrderItems_Order_Product_Size UNIQUE (OrderId, ProductId, SizeId),
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders (OrderId) ON DELETE CASCADE,
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products (ProductId),
    CONSTRAINT FK_OrderItems_Sizes FOREIGN KEY (SizeId) REFERENCES dbo.Sizes (SizeId),
    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice >= 0)
);
GO

CREATE INDEX IX_Users_RoleId ON dbo.Users (RoleId);
CREATE INDEX IX_Subcategories_CategoryId ON dbo.Subcategories (CategoryId);
CREATE INDEX IX_Products_SubcategoryId ON dbo.Products (SubcategoryId);
CREATE INDEX IX_StockItems_SizeId ON dbo.StockItems (SizeId);
CREATE INDEX IX_Orders_CustomerId ON dbo.Orders (CustomerId);
CREATE INDEX IX_Orders_OrderDate ON dbo.Orders (OrderDate);
CREATE INDEX IX_OrderItems_ProductId ON dbo.OrderItems (ProductId);
CREATE INDEX IX_OrderItems_SizeId ON dbo.OrderItems (SizeId);
GO


SET IDENTITY_INSERT dbo.Roles ON;
INSERT INTO dbo.Roles (RoleId, RoleName) VALUES
    (1, N'Администратор'),
    (2, N'Менеджер'),
    (3, N'Авторизованный пользователь');
SET IDENTITY_INSERT dbo.Roles OFF;
GO

SET IDENTITY_INSERT dbo.Users ON;
INSERT INTO dbo.Users (UserId, LastName, FirstName, MiddleName, Login, RoleId) VALUES
    (1, N'Иванов', N'Иван', N'Сергеевич', N'admin', 1),
    (2, N'Петров', N'Пётр', N'Алексеевич', N'manager', 2),
    (3, N'Сидорова', N'Анна', N'Дмитриевна', N'user', 3),
    (4, N'Кузнецова', N'Екатерина', N'Андреевна', N'manager2', 2),
    (5, N'Смирнов', N'Дмитрий', N'Владимирович', N'user2', 3),
    (6, N'Попов', N'Алексей', N'Николаевич', N'admin2', 1),
    (7, N'Васильева', N'Ольга', N'Игоревна', N'user3', 3),
    (8, N'Соколов', N'Павел', N'Викторович', N'manager3', 2),
    (9, N'Михайлова', N'Татьяна', N'Юрьевна', N'user4', 3),
    (10, N'Новикова', N'Наталья', N'Сергеевна', N'manager4', 2),
    (11, N'Фёдоров', N'Андрей', N'Максимович', N'admin3', 1),
    (12, N'Морозов', N'Сергей', N'Павлович', N'user5', 3),
    (13, N'Волкова', N'Юлия', N'Александровна', N'manager5', 2),
    (14, N'Алексеев', N'Артём', N'Евгеньевич', N'user6', 3),
    (15, N'Лебедева', N'Ирина', N'Владимировна', N'user7', 3),
    (16, N'Егоров', N'Никита', N'Денисович', N'manager6', 2),
    (17, N'Павлова', N'Елена', N'Петровна', N'user8', 3),
    (18, N'Козлов', N'Роман', N'Олегович', N'admin4', 1),
    (19, N'Степанова', N'Виктория', N'Романовна', N'manager7', 2),
    (20, N'Николаев', N'Владимир', N'Иванович', N'user9', 3);
SET IDENTITY_INSERT dbo.Users OFF;
GO

SET IDENTITY_INSERT dbo.Categories ON;
INSERT INTO dbo.Categories (CategoryId, CategoryName) VALUES
    (1, N'Детская обувь'),
    (2, N'Женская обувь'),
    (3, N'Мужская обувь');
SET IDENTITY_INSERT dbo.Categories OFF;
GO

SET IDENTITY_INSERT dbo.Subcategories ON;
INSERT INTO dbo.Subcategories (SubcategoryId, SubcategoryName, CategoryId) VALUES
    (1, N'Кроссовки', 1),
    (2, N'Сапоги', 1),
    (3, N'Босоножки', 1),
    (4, N'Туфли', 1),
    (5, N'Сапоги', 2),
    (6, N'Босоножки', 2),
    (7, N'Туфли', 2),
    (8, N'Кроссовки', 2),
    (9, N'Кроссовки', 3),
    (10, N'Туфли', 3),
    (11, N'Ботинки', 3);
SET IDENTITY_INSERT dbo.Subcategories OFF;
GO

SET IDENTITY_INSERT dbo.Products ON;
INSERT INTO dbo.Products (ProductId, Name, SubcategoryId, Manufacturer, Description, Composition, Price, ImageFileName) VALUES
    (1, N'Кроссовки детские «Звёздочка» экокожа', 1, N'Малыш-Спорт', N'Кроссовки детские «Звёздочка» экокожа. Производитель: ООО «Малыш-Спорт», г. Смоленск', N'Верх — экокожа (полиуретан на хлопковой основе), подкладка — хлопок 100%, подошва — ПВХ', 2190, N'IMG_KS_195217.png'),
    (2, N'Кроссовки детские «Гонщик» экокожа', 1, N'Топ-Топ', N'Кроссовки детские «Гонщик» экокожа. Производитель: Фабрика «Топ-Топ», г. Киров', N'Верх — экокожа (микрофибра), подкладка — текстиль сетчатый (полиэстер), подошва — термопластичная резина (ТЭП)', 2490, N'IMG_KS_195213.png'),
    (3, N'Кроссовки детские «Радуга» экокожа перфорированная', 1, N'Лапушка', N'Кроссовки детские «Радуга» экокожа перфорированная. Производитель: ИП Смирнова Л.В. (бренд «Лапушка»), г. Вологда', N'Верх — экокожа перфорированная, вставки — нейлон, стелька — ортопедическая с латексной подушкой, подошва — ЭВА', 1990, N'IMG_KS_195222.png'),
    (4, N'Сапожки детские «Снежинка» зимние на меху', 2, N'Тёплые ножки', N'Сапожки детские «Снежинка» зимние на меху. Производитель: ООО «Тёплые ножки», г. Новосибирск', N'Верх — экокожа морозостойкая, утеплитель — искусственный мех (акрил 70%, полиэстер 30%), подкладка — флис, подошва — термоэластопласт (ТЭП)', 3490, N'IMG_KB_185501.png'),
    (5, N'Сапожки детские «Медвежонок» демисезонные непромокаемые', 2, N'Северята', N'Сапожки детские «Медвежонок» демисезонные непромокаемые. Производитель: Компания «Северята», г. Архангельск', N'Верх — плащёвая ткань с водоотталкивающей пропиткой (полиэстер 100%), отделка — экокожа, подкладка — микрофибра, мембрана — AirTex, подошва — резина', 3190, N'IMG_KB_164816.png'),
    (6, N'Сапожки детские «Принцесса» кожаные', 2, N'Весна', N'Сапожки детские «Принцесса» кожаные. Производитель: Мастерская «Весна», г. Тула', N'Верх — натуральная кожа (КРС), подкладка — шерсть натуральная (70%), байка (30%), стелька — войлочная, подошва — полиуретан', 4290, N'IMG_KB_164811.png'),
    (7, N'Сандалии детские «Пчёлка» ортопедические летние', 3, N'Здоровый шаг', N'Сандалии детские «Пчёлка» ортопедические летние. Производитель: ООО «Здоровый шаг», г. Воронеж', N'Верх — нубук натуральный, подкладка — кожа растительного дубления, стелька — анатомическая с супинатором (латекс + пробка), подошва — каучук', 2790, N'IMG_KSd_195207.png'),
    (8, N'Сандалии детские «Морячок» текстильные с фиксатором', 3, N'Карапуз', N'Сандалии детские «Морячок» текстильные с фиксатором. Производитель: ИП Кузнецов А.Д. (бренд «Карапуз»), г. Краснодар', N'Верх — джинсовая ткань (хлопок 100%), окантовка — искусственная кожа, подкладка — хлопок, подошва — ЭВА лёгкая', 1690, N'IMG_KSd_185508.png'),
    (9, N'Туфли детские «Бантик» лаковые праздничные', 4, N'Маленький франт', N'Туфли детские «Бантик» лаковые праздничные. Производитель: Дом обуви «Маленький франт», г. Москва', N'Верх — искусственная лаковая кожа (ПВХ), носок усиленный — термопластичный полиуретан, подкладка — кожа искусственная дышащая, стелька — анатомическая с амортизацией, подошва — полиуретан', 2390, N'IMG_KSho_185512.png'),
    (10, N'Сапоги зимние натуральная кожа', 5, N'Барбари', N'Сапоги женские зимние, нескользящая, устойчивая подошва, натуральный мех. Производитель: Дом обуви «Барбари», г. Новороссийск', N'Верх — натуральная кожа, подкладка — евромех, натуральный мех, текстильный утеплитель, подошва — резина', 25000, N'IMG_WB_170905.png'),
    (11, N'Сапоги осенние натуральная кожа', 5, N'Барбари', N'Сапоги женские демисезонные из высококачественной натуральной кожи. Производитель: Дом обуви «Барбари», г. Новороссийск', N'Верх — натуральная кожа, подкладка — текстильный утеплитель, стелька — текстиль, подошва — ТПР', 15000, N'IMG_WB_170859.png'),
    (12, N'Сапоги трубы демисезонные замшевые', 5, N'Твой комфорт', N'Сапоги женские демисезонные замшевые. Производитель: ОАО «Твой комфорт», г. Ярославль', N'Верх — натуральная замша, утепленные, тракторная подошва, стелька — байка, подошва — резина', 17000, N'IMG_WB_170906.png'),
    (13, N'Босоножки «Песчаный берег» коричневые', 6, N'Стиль и комфорт', N'Коричневая кожаная модель с открытым носком, боковой пряжкой и закрытым каблуком. Производитель: ИП «Стиль и комфорт», г. Санкт-Петербург', N'Верх — 100% козья кожа, подкладка — 100% кожа; подошва: 100% кожа', 7500, N'IMG_WSd_174332.png'),
    (14, N'Женские босоножки «Черный кофе» со скульптурным каблуком', 6, N'Кожевенные традиции', N'Открытый носок и ремешок со сборной пряжкой, низкий каблук и резиновая подошва гарантируют комфорт. Производитель: ЗАО «Кожевенные традиции», г. Вятка', N'Верх — кожа собственного производств, подкладка — кожа; подошва: резина', 5600, N'IMG_WSd_185156.png'),
    (15, N'Босоножки женские «Летний бриз»', 6, N'Модный силуэт', N'Босоножки женские кожаные белые, регулируемый ремешок, закрытый каблук и кожаная подошва. Производитель: ООО «Модный силуэт», г. Кострома', N'Верх — натуральная кожа, подкладка — натуральная кожа, подошва — кожа', 7130, N'IMG_WSd_185551.png'),
    (16, N'Демисезонные туфли натуральная кожа', 7, N'Модный силуэт', N'Комфортные лаконичные лодочки, классический дизайна с современными акцентами. Производитель: ООО «Модный силуэт», г. Кострома', N'Верх — натуральная овечья кожа, подкладка и стелька — натуральная овечья кожа, подошва — резина', 12340, N'IMG_WSho_174409.png'),
    (17, N'Туфли женские натуральная кожа с металлическими вставками', 7, N'Кожевенные традиции', N'Стильные туфли для весеннего и летнего сезона. Производитель: ЗАО «Кожевенные традиции», г. Вятка', N'Верх — натуральная телячьей кожа, металлическая пряжка, подкладка и стелька— натуральная овечья кожа, подошва — резина', 7757, N'IMG_WSho_185202.png'),
    (18, N'Туфли классические лодочки натуральная кожа', 7, N'Стиль и комфорт', N'Модель из натуральной кожи, классический острый носок и изящная шпилька. Производитель: ИП «Стиль и комфорт», г. Санкт-Петербург', N'Верх — натуральная кожа, подкладка и стелька — натуральная кожа, подошва — тунит', 7550, N'IMG_WSho_185545.png'),
    (19, N'Кроссовки белые с оранжевым и красным', 8, N'Топ-Топ', N'Многослойный верх из кожи и текстиля. Производитель: Фабрика «Топ-Топ», г. Киров', N'Верх — 70% кожа, 30% текстиль, подкладка — текстиль, подошва — резина', 9450, N'IMG_WS_174110.png'),
    (20, N'Кроссовки летние кожаные', 8, N'Топ-Топ', N'Уверенность на каждом шагу. Материал обеспечивает долговечность и комфорт при носке. Производитель: Фабрика «Топ-Топ», г. Киров', N'Верх — 87% кожа, 11% текстиль, 2% синтетика; подкладка: 100% текстиль; подошва: резина, пластик', 8565, N'IMG_WS_185528.png'),
    (21, N'Кроссовки кожаные', 8, N'Стиль и комфорт', N'Кроссовки женские из натуральной кожи. Производитель: ИП «Стиль и комфорт», г. Санкт-Петербург', N'Верх — натуральная кожа, подкладка — кожа, подошва — полиуретан', 8765, N'IMG_WS_185535.png'),
    (22, N'Кроссовки «Стиль и комфорт»', 8, N'Стиль и комфорт', N'Кроссовки женские из натуральной кожи и синтетических материалов, сетчатые вставки. Производитель: ИП «Стиль и комфорт», г. Санкт-Петербург', N'Верх — 70% кожа, 20% полиамид, 10% полиуретан; подкладка — текстиль, подошва — ТПУ', 7795, N'IMG_WS_185538.png'),
    (23, N'Кроссовки для бега «Драйв»', 9, N'Азимут', N'Сочетание стиля, комфорта и современных технологий. Производитель: Фабрика «Азимут», г. Санкт-Петербург', N'Верх — сетка, подкладка — текстиль, подошва — резина', 6550, N'IMG_MS_185531.png'),
    (24, N'Кроссовки «Азимут Бег»', 9, N'Азимут', N'Универсальный выбор для повседневного использования. Производитель: Фабрика «Азимут», г. Санкт-Петербург', N'Верх — 6% кожа, 29% текстиль, 15% полимерные материалы; подкладка — 100% текстиль; подошва — полимерные материалы, резина', 7890, N'IMG_MS_185532.png'),
    (25, N'Кроссовки', 9, N'Топ-Топ', N'Кроссовки для мужчин, идеальное сочетание стиля и комфорта. Производитель: Фабрика «Топ-Топ», г. Киров', N'Верх — 56% кожа, 29% текстиль, 15% полимерные материалы; подкладка — 100% текстиль; подошва — полимерные материалы, резина', 9567, N'IMG_MS_185533.png'),
    (26, N'Черные туфли в классическом стиле — база для деловых образов', 10, N'Барбари', N'Модель выполнена из натуральной кожи, на резиновой подошве. Производитель: Дом обуви «Барбари», г. Новороссийск', N'Верх — натуральная кожа, подкладка — текстиль, стелька — натуральная кожа, подошва — резина', 24569, N'IMG_MSho_190514.png'),
    (27, N'Туфли мужские светлые классика демисезонные', 10, N'Берестов', N'Туфли на низком каблуке кожаные', N'Верх — натуральная кожа, подкладка — текстиль, стелька — натуральная кожа, подошва — ТЭП', 10155, N'IMG_MSho_190518.png'),
    (28, N'Туфли из натуральной кожи', 10, N'Берестов', N'Модель выполнена из натуральной кожи, на резиновой подошве, поддеживает классический и деловой стиль образов. Производитель: Дом обуви «Берестов», г. Москва', N'Верх — натуральная кожа, подкладка — натуральная кожа, стелька — натуральная кожа, подошва — резина', 25625, N'IMG_MSho_191612.png'),
    (29, N'Ботинки мужские демисезонные', 11, N'Барбари', N'Ботинки из натуральной кожи темно-коричневого и черного цвета на шнурках. Производитель: Дом обуви «Берестов», г. Москва', N'Верх — натуральная кожа, подкладка — текстиль, подошва — искусственный материал', 21500, N'IMG_MB_174349.png'),
    (30, N'Ботинки черные из натуральной кожи', 11, N'Кожевенные традиции', N'Ботинки представляют баланс традиций и современности. Выполнены из натуральной кожи насыщенного черного цвета. Производитель: ЗАО «Кожевенные традиции», г. Вятка', N'Верх — натуральная кожа, подкладка — ворсин, стелька — ворсин, подошва — тунит', 14567, N'IMG_MB_191200.png'),
    (31, N'Ботинки зимние классические', 11, N'Барбари', N'Выбор на каждый день — натуральная кожа, натуральный мех. Производитель: Дом обуви «Барбари», г. Новороссийск', N'Верх — натуральная кожа, подкладка — натуральный мех, стелька — натуральный мех, подошва — ТЭП', 15670, N'IMG_MB_191205.png');
SET IDENTITY_INSERT dbo.Products OFF;
GO

SET IDENTITY_INSERT dbo.Sizes ON;
INSERT INTO dbo.Sizes (SizeId, SizeValue) VALUES
    (1, 18.0),
    (2, 19.0),
    (3, 20.0),
    (4, 21.0),
    (5, 22.0),
    (6, 23.0),
    (7, 24.0),
    (8, 25.0),
    (9, 26.0),
    (10, 27.0),
    (11, 28.0),
    (12, 29.0),
    (13, 30.0),
    (14, 31.0),
    (15, 32.0),
    (16, 33.0),
    (17, 34.0),
    (18, 35.0),
    (19, 36.0),
    (20, 36.5),
    (21, 37.0),
    (22, 37.5),
    (23, 38.0),
    (24, 38.5),
    (25, 39.0),
    (26, 39.5),
    (27, 40.0),
    (28, 40.5),
    (29, 41.0),
    (30, 41.5),
    (31, 42.0),
    (32, 42.5),
    (33, 43.0),
    (34, 44.0),
    (35, 45.0);
SET IDENTITY_INSERT dbo.Sizes OFF;
GO

SET IDENTITY_INSERT dbo.StockItems ON;
INSERT INTO dbo.StockItems (StockItemId, ProductId, SizeId, Quantity) VALUES
    (1, 1, 3, 20),
    (2, 1, 4, 20),
    (3, 1, 5, 20),
    (4, 1, 6, 20),
    (5, 1, 7, 20),
    (6, 1, 8, 20),
    (7, 2, 16, 2),
    (8, 2, 17, 2),
    (9, 3, 2, 30),
    (10, 3, 3, 30),
    (11, 4, 2, 15),
    (12, 4, 3, 15),
    (13, 5, 4, 5),
    (14, 5, 5, 5),
    (15, 5, 6, 5),
    (16, 6, 1, 4),
    (17, 6, 2, 4),
    (18, 6, 3, 4),
    (19, 7, 4, 4),
    (20, 7, 5, 4),
    (21, 7, 6, 4),
    (22, 7, 7, 4),
    (23, 8, 10, 7),
    (24, 8, 11, 7),
    (25, 8, 12, 7),
    (26, 8, 13, 7),
    (27, 9, 1, 7),
    (28, 9, 2, 7),
    (29, 9, 3, 7),
    (30, 10, 19, 12),
    (31, 10, 21, 12),
    (32, 11, 25, 2),
    (33, 11, 27, 2),
    (34, 12, 21, 5),
    (35, 12, 25, 5),
    (36, 12, 27, 5),
    (37, 13, 19, 10),
    (38, 13, 21, 10),
    (39, 13, 23, 10),
    (40, 13, 25, 10),
    (41, 13, 27, 10),
    (42, 14, 18, 3),
    (43, 15, 21, 23),
    (44, 15, 25, 23),
    (45, 15, 27, 23),
    (46, 16, 19, 25),
    (47, 16, 21, 25),
    (48, 16, 23, 25),
    (49, 17, 19, 4),
    (50, 17, 23, 4),
    (51, 17, 25, 4),
    (52, 17, 27, 4),
    (53, 18, 18, 9),
    (54, 18, 23, 9),
    (55, 19, 18, 2),
    (56, 19, 19, 2),
    (57, 20, 21, 5),
    (58, 20, 22, 5),
    (59, 20, 23, 5),
    (60, 20, 24, 5),
    (61, 21, 18, 16),
    (62, 21, 19, 16),
    (63, 21, 23, 16),
    (64, 21, 25, 16),
    (65, 22, 18, 3),
    (66, 22, 23, 3),
    (67, 23, 30, 18),
    (68, 23, 31, 18),
    (69, 23, 32, 18),
    (70, 23, 33, 18),
    (71, 24, 23, 50),
    (72, 24, 24, 50),
    (73, 24, 25, 50),
    (74, 24, 26, 50),
    (75, 24, 27, 50),
    (76, 24, 29, 50),
    (77, 25, 29, 3),
    (78, 25, 31, 3),
    (79, 25, 34, 3),
    (80, 26, 27, 23),
    (81, 26, 29, 23),
    (82, 26, 33, 23),
    (83, 27, 31, 15),
    (84, 27, 33, 15),
    (85, 27, 34, 15),
    (86, 28, 34, 3),
    (87, 29, 29, 1),
    (88, 29, 31, 1),
    (89, 30, 31, 20),
    (90, 30, 33, 20),
    (91, 31, 29, 30),
    (92, 31, 31, 30);
SET IDENTITY_INSERT dbo.StockItems OFF;
GO

SET IDENTITY_INSERT dbo.Orders ON;
INSERT INTO dbo.Orders (OrderId, OrderDate, CustomerId) VALUES
    (1, CONVERT(DATETIME2(0), N'2026-04-02T00:00:00', 126), 3),
    (2, CONVERT(DATETIME2(0), N'2026-04-05T00:00:00', 126), 17),
    (3, CONVERT(DATETIME2(0), N'2026-04-08T00:00:00', 126), 7),
    (4, CONVERT(DATETIME2(0), N'2026-04-12T00:00:00', 126), 15),
    (5, CONVERT(DATETIME2(0), N'2026-04-18T00:00:00', 126), 12),
    (6, CONVERT(DATETIME2(0), N'2026-04-22T00:00:00', 126), 9),
    (7, CONVERT(DATETIME2(0), N'2026-04-25T00:00:00', 126), 14),
    (8, CONVERT(DATETIME2(0), N'2026-04-28T00:00:00', 126), 20),
    (9, CONVERT(DATETIME2(0), N'2026-05-05T00:00:00', 126), 5),
    (10, CONVERT(DATETIME2(0), N'2026-05-08T00:00:00', 126), 17);
SET IDENTITY_INSERT dbo.Orders OFF;
GO

SET IDENTITY_INSERT dbo.OrderItems ON;
INSERT INTO dbo.OrderItems (OrderItemId, OrderId, ProductId, SizeId, Quantity, UnitPrice) VALUES
    (1, 1, 1, 3, 1, 2190),
    (2, 1, 7, 5, 1, 2790),
    (3, 2, 10, 19, 1, 25000),
    (4, 2, 13, 23, 1, 7500),
    (5, 3, 12, 21, 1, 17000),
    (6, 3, 20, 21, 1, 8565),
    (7, 3, 22, 18, 1, 7795),
    (8, 4, 17, 23, 1, 7757),
    (9, 4, 16, 23, 1, 12340),
    (10, 4, 15, 25, 1, 7130),
    (11, 4, 21, 19, 1, 8765),
    (12, 4, 11, 25, 1, 15000),
    (13, 5, 25, 29, 1, 9567),
    (14, 5, 29, 29, 1, 21500),
    (15, 5, 24, 25, 1, 7890),
    (16, 6, 26, 27, 1, 24569),
    (17, 6, 30, 31, 1, 14567),
    (18, 6, 31, 29, 1, 15670),
    (19, 7, 6, 1, 1, 4290),
    (20, 7, 1, 4, 2, 2190),
    (21, 7, 8, 11, 1, 1690),
    (22, 8, 28, 34, 1, 25625),
    (23, 8, 24, 27, 3, 7890),
    (24, 8, 23, 33, 2, 6550),
    (25, 9, 2, 16, 1, 2490),
    (26, 9, 5, 5, 2, 3190),
    (27, 10, 18, 18, 1, 7550),
    (28, 10, 15, 21, 1, 7130),
    (29, 10, 16, 19, 1, 12340),
    (30, 10, 21, 18, 2, 8765);
SET IDENTITY_INSERT dbo.OrderItems OFF;
GO

DBCC CHECKIDENT (N'dbo.Roles', RESEED) WITH NO_INFOMSGS;
DBCC CHECKIDENT (N'dbo.Users', RESEED) WITH NO_INFOMSGS;
DBCC CHECKIDENT (N'dbo.Categories', RESEED) WITH NO_INFOMSGS;
DBCC CHECKIDENT (N'dbo.Subcategories', RESEED) WITH NO_INFOMSGS;
DBCC CHECKIDENT (N'dbo.Products', RESEED) WITH NO_INFOMSGS;
DBCC CHECKIDENT (N'dbo.Sizes', RESEED) WITH NO_INFOMSGS;
DBCC CHECKIDENT (N'dbo.StockItems', RESEED) WITH NO_INFOMSGS;
DBCC CHECKIDENT (N'dbo.Orders', RESEED) WITH NO_INFOMSGS;
DBCC CHECKIDENT (N'dbo.OrderItems', RESEED) WITH NO_INFOMSGS;
GO

