IF DB_ID('HemoLinkApp') IS NULL
    PRINT 'HemoLinkApp will be created.';
ELSE
    PRINT 'HemoLinkApp already exists. Existing data will not be deleted.';
GO
IF DB_ID('HemoLinkApp') IS NULL
    CREATE DATABASE HemoLinkApp;
GO
USE HemoLinkApp;
GO
CREATE TABLE Blood_Center(
 Center_ID INT IDENTITY PRIMARY KEY, Center_Name NVARCHAR(100) NOT NULL, License_Number NVARCHAR(40) UNIQUE NOT NULL,
 Street_Address NVARCHAR(150), City NVARCHAR(60), GPS_Latitude DECIMAL(9,6), GPS_Longitude DECIMAL(9,6),
 Storage_Capacity_Liters INT, Contact_Phone NVARCHAR(20));
CREATE TABLE Donor(
 Donor_ID INT IDENTITY PRIMARY KEY, National_ID CHAR(14) UNIQUE NOT NULL, First_Name NVARCHAR(50) NOT NULL, Last_Name NVARCHAR(50) NOT NULL,
 Date_Of_Birth DATE NOT NULL, Gender CHAR(1) CHECK(Gender IN('M','F')), ABO_Group VARCHAR(2) CHECK(ABO_Group IN('A','B','AB','O')),
 Rh_Factor CHAR(1) CHECK(Rh_Factor IN('+','-')), Contact_Number NVARCHAR(20), Eligibility_Status VARCHAR(20) DEFAULT 'Eligible',
 Points INT NOT NULL DEFAULT 0);
CREATE TABLE Donation_Encounter(
 Encounter_ID INT IDENTITY PRIMARY KEY, Donor_ID INT NOT NULL REFERENCES Donor, Center_ID INT NOT NULL REFERENCES Blood_Center,
 Collection_Timestamp DATETIME2 DEFAULT SYSDATETIME(), Systolic_BP INT, Diastolic_BP INT, Hemoglobin_g_dL DECIMAL(4,1),
 Body_Weight_Kg DECIMAL(5,1), Volume_Collected_mL INT, Deferral_Reason NVARCHAR(150));
CREATE TABLE Component_Type(
 Component_Type_ID INT IDENTITY PRIMARY KEY, Component_Name NVARCHAR(50) NOT NULL, Standard_Shelf_Life_Days INT NOT NULL,
 Min_Storage_Temp_C DECIMAL(5,1), Max_Storage_Temp_C DECIMAL(5,1), Agitation_Required BIT DEFAULT 0);
CREATE TABLE Storage_Unit(
 Storage_Unit_ID INT IDENTITY PRIMARY KEY, Center_ID INT NOT NULL REFERENCES Blood_Center, Unit_Type NVARCHAR(40),
 Target_Temp_C DECIMAL(5,1), Current_Temp_C DECIMAL(5,1), Max_Bag_Capacity INT, Operational_Status VARCHAR(20) DEFAULT 'Operational');
CREATE TABLE Blood_Unit(
 Unit_Barcode VARCHAR(30) PRIMARY KEY, Encounter_ID INT NOT NULL REFERENCES Donation_Encounter, Component_Type_ID INT NOT NULL REFERENCES Component_Type,
 Storage_Unit_ID INT NULL REFERENCES Storage_Unit, Extraction_Date DATE NOT NULL, Expiry_Date DATE NOT NULL, Volume_mL INT,
 Current_Status VARCHAR(20) NOT NULL DEFAULT 'Quarantine' CHECK(Current_Status IN('Quarantine','Available','Reserved','Transfused','Disposed')));
CREATE TABLE Viral_Screening_Assay(
 Assay_ID INT IDENTITY PRIMARY KEY, Unit_Barcode VARCHAR(30) NOT NULL REFERENCES Blood_Unit, Lab_Technician_ID INT,
 HIV_Test_Result VARCHAR(10), HBV_Test_Result VARCHAR(10), HCV_Test_Result VARCHAR(10), Syphilis_Test_Result VARCHAR(10),
 Testing_Timestamp DATETIME2 DEFAULT SYSDATETIME(), Overall_Certification VARCHAR(10));
CREATE TABLE Hospital_Facility(
 Hospital_ID INT IDENTITY PRIMARY KEY, Facility_Name NVARCHAR(100) NOT NULL, Facility_Tier NVARCHAR(40), Emergency_Room_Count INT,
 City NVARCHAR(60), Dispatch_Contact_Email NVARCHAR(100), Delivery_Dock_Address NVARCHAR(150));
CREATE TABLE Physician(
 Physician_ID INT IDENTITY PRIMARY KEY, Medical_Syndicate_ID NVARCHAR(30) UNIQUE, Full_Name NVARCHAR(100) NOT NULL, Specialization NVARCHAR(60),
 Hospital_ID INT NOT NULL REFERENCES Hospital_Facility, Contact_Phone NVARCHAR(20), Prescribing_License_Status VARCHAR(20) DEFAULT 'Active');
CREATE TABLE Blood_Requisition(
 Requisition_ID INT IDENTITY PRIMARY KEY, Hospital_ID INT NOT NULL REFERENCES Hospital_Facility, Physician_ID INT NOT NULL REFERENCES Physician,
 Recipient_National_ID CHAR(14), Recipient_ABO VARCHAR(2), Recipient_Rh CHAR(1), Required_Component_ID INT NOT NULL REFERENCES Component_Type,
 Units_Requested INT NOT NULL, Urgency_Tier VARCHAR(20) NOT NULL, Order_Timestamp DATETIME2 DEFAULT SYSDATETIME(), Fulfillment_Status VARCHAR(20) DEFAULT 'Pending');
CREATE TABLE Crossmatch_Record(
 Crossmatch_ID INT IDENTITY PRIMARY KEY, Requisition_ID INT NOT NULL REFERENCES Blood_Requisition, Unit_Barcode VARCHAR(30) NOT NULL REFERENCES Blood_Unit,
 Technician_ID INT, Crossmatch_Method VARCHAR(30), Agglutination_Observed BIT, Compatibility_Result VARCHAR(20), Testing_Date DATE DEFAULT GETDATE());
CREATE TABLE Transfer_Shipment(
 Shipment_ID INT IDENTITY PRIMARY KEY, Dispatch_Center_ID INT NOT NULL REFERENCES Blood_Center, Destination_Hospital_ID INT NOT NULL REFERENCES Hospital_Facility,
 Logistics_Agent_ID INT, Dispatch_Timestamp DATETIME2 DEFAULT SYSDATETIME(), Delivery_Timestamp DATETIME2 NULL,
 Transport_Cooler_Barcode VARCHAR(30), Cold_Chain_Integrity_Verified BIT DEFAULT 1);
CREATE TABLE App_User(
 User_ID INT IDENTITY PRIMARY KEY, Username NVARCHAR(40) UNIQUE NOT NULL, Password_Hash VARBINARY(64) NOT NULL, Salt VARBINARY(16) NOT NULL,
 Full_Name NVARCHAR(100) NOT NULL, Role VARCHAR(20) NOT NULL CHECK(Role IN('Specialist','Physician','Admin','Donor')),
 Center_ID INT NULL REFERENCES Blood_Center, Hospital_ID INT NULL REFERENCES Hospital_Facility, Physician_ID INT NULL REFERENCES Physician, Donor_ID INT NULL REFERENCES Donor);
CREATE TABLE Reward(
 Reward_ID INT IDENTITY PRIMARY KEY, Title_En NVARCHAR(100) NOT NULL, Title_Ar NVARCHAR(100) NOT NULL, Partner NVARCHAR(80),
 Points_Cost INT NOT NULL CHECK(Points_Cost>0), Stock INT NOT NULL CHECK(Stock>=0));
CREATE TABLE Voucher(
 Voucher_ID INT IDENTITY PRIMARY KEY, Code VARCHAR(20) UNIQUE NOT NULL, Reward_ID INT NOT NULL REFERENCES Reward, Donor_ID INT NOT NULL REFERENCES Donor,
 Issued_At DATETIME2 DEFAULT SYSDATETIME(), Used BIT DEFAULT 0);
CREATE TABLE Emergency_Alert(
 Alert_ID INT IDENTITY PRIMARY KEY, ABO_Group VARCHAR(2) NOT NULL, Rh_Factor CHAR(1) NOT NULL, Message NVARCHAR(200),
 Created_At DATETIME2 DEFAULT SYSDATETIME(), Created_By INT NULL REFERENCES App_User);
CREATE TABLE Appointment(
 Appointment_ID INT IDENTITY PRIMARY KEY, Donor_ID INT NOT NULL REFERENCES Donor, Center_ID INT NOT NULL REFERENCES Blood_Center,
 Slot DATETIME2 NOT NULL, Status VARCHAR(15) NOT NULL DEFAULT 'Booked' CHECK(Status IN('Booked','Completed','Cancelled')), Created_At DATETIME2 DEFAULT SYSDATETIME());
CREATE TABLE Temperature_Log(
 Log_ID INT IDENTITY PRIMARY KEY, Storage_Unit_ID INT NOT NULL REFERENCES Storage_Unit, Temp_C DECIMAL(5,1) NOT NULL, Breach BIT NOT NULL, Logged_At DATETIME2 DEFAULT SYSDATETIME());
GO
INSERT Reward(Title_En,Title_Ar,Partner,Points_Cost,Stock) VALUES
(N'Free health checkup',N'فحص طبي مجاني',N'Partner Laboratory',100,20),
(N'20% pharmacy discount',N'خصم 20% في الصيدلية',N'Partner Pharmacy',150,50),
(N'Free coffee voucher',N'مشروب مجاني',N'Partner Cafe',60,100),
(N'Priority hospital appointment',N'أولوية في حجز موعد بالمستشفى',N'Partner Hospital',300,5);
GO
INSERT Component_Type VALUES(N'PRBC',42,2,6,0),(N'Platelets',5,20,24,1),(N'FFP',365,-30,-18,0),(N'Cryoprecipitate',365,-30,-18,0);
INSERT Blood_Center VALUES(N'Cairo Central Blood Bank','LIC-001',N'Ramses St',N'Cairo',30.0444,31.2357,900,'0225750000'),
(N'Giza Regional Blood Bank','LIC-002',N'Pyramids Rd',N'Giza',30.0131,31.2089,600,'0233830000'),
(N'Alexandria Blood Center','LIC-003',N'Corniche Rd',N'Alexandria',31.2001,29.9187,500,'0334870000');
INSERT Storage_Unit VALUES
(1,N'Walk-In Refrigerator',4,4.1,300,'Operational'),(1,N'Platelet Agitator',22,22,80,'Operational'),(1,N'Ultra-Low Freezer',-30,-29,200,'Operational'),
(2,N'Walk-In Refrigerator',4,4.3,250,'Operational'),(2,N'Platelet Agitator',22,22,80,'Operational'),(2,N'Ultra-Low Freezer',-30,-29,180,'Operational'),
(3,N'Walk-In Refrigerator',4,4.0,200,'Operational'),(3,N'Platelet Agitator',22,22,70,'Operational'),(3,N'Ultra-Low Freezer',-30,-29,150,'Operational');
INSERT Hospital_Facility VALUES(N'Kasr Al Ainy Hospital',N'Level-1 Trauma',12,N'Cairo','er@kasralainy.eg',N'Gate 3'),
(N'Dar Al Fouad Hospital',N'Level-1 Trauma',8,N'Giza','er@daralfouad.eg',N'Dock A'),
(N'Alexandria Main University Hospital',N'Community Hospital',5,N'Alexandria','er@alexmain.eg',N'Gate 1');
INSERT Physician VALUES('SYN-1001',N'Dr. Omar Hassan',N'Trauma Surgery',1,'01011111111','Active'),
('SYN-1002',N'Dr. Mona Adel',N'Hematology',2,'01022222222','Active'),('SYN-1003',N'Dr. Karim Nabil',N'Anesthesia',3,'01033333333','Active');
DECLARE @i INT=1;
WHILE @i<=40 BEGIN
 INSERT Donor(National_ID,First_Name,Last_Name,Date_Of_Birth,Gender,ABO_Group,Rh_Factor,Contact_Number,Points)
 VALUES(RIGHT('00000000000000'+CAST(29000000000000+@i*7919 AS VARCHAR(14)),14),N'Donor'+CAST(@i AS NVARCHAR(3)),N'Egypt',DATEADD(YEAR,-(20+@i%25),GETDATE()),
 CASE WHEN @i%3=0 THEN 'F' ELSE 'M' END,CHOOSE(@i%4+1,'O','A','B','AB'),CASE WHEN @i%5=0 THEN '-' ELSE '+' END,'0100000'+RIGHT('0000'+CAST(@i AS VARCHAR(4)),4),10);
 INSERT Donation_Encounter(Donor_ID,Center_ID,Systolic_BP,Diastolic_BP,Hemoglobin_g_dL,Body_Weight_Kg,Volume_Collected_mL)
 VALUES(@i,1+@i%3,118,76,13.5,72,450);
 INSERT Blood_Unit(Unit_Barcode,Encounter_ID,Component_Type_ID,Storage_Unit_ID,Extraction_Date,Expiry_Date,Volume_mL,Current_Status)
 VALUES('HL'+RIGHT('000000'+CAST(@i AS VARCHAR(6)),6),@i,1+@i%4,
 (SELECT TOP 1 Storage_Unit_ID FROM Storage_Unit WHERE Center_ID=1+@i%3 AND Unit_Type=CASE WHEN 1+@i%4=2 THEN N'Platelet Agitator' WHEN 1+@i%4 IN(3,4) THEN N'Ultra-Low Freezer' ELSE N'Walk-In Refrigerator' END),
 DATEADD(DAY,-(@i%20),GETDATE()),DATEADD(DAY,(@i*3%45)-3,GETDATE()),300,CASE WHEN @i%9=0 THEN 'Quarantine' ELSE 'Available' END);
 INSERT Viral_Screening_Assay(Unit_Barcode,HIV_Test_Result,HBV_Test_Result,HCV_Test_Result,Syphilis_Test_Result,Overall_Certification)
 VALUES('HL'+RIGHT('000000'+CAST(@i AS VARCHAR(6)),6),'Negative','Negative','Negative','Negative','Certified');
 SET @i+=1;
END
GO
CREATE VIEW vw_Inventory AS
SELECT u.Unit_Barcode,c.Component_Name,d.ABO_Group,d.Rh_Factor,u.Extraction_Date,u.Expiry_Date,DATEDIFF(DAY,GETDATE(),u.Expiry_Date) Days_Left,
 u.Current_Status,bc.Center_Name,u.Volume_mL
FROM Blood_Unit u JOIN Component_Type c ON c.Component_Type_ID=u.Component_Type_ID
JOIN Donation_Encounter e ON e.Encounter_ID=u.Encounter_ID JOIN Donor d ON d.Donor_ID=e.Donor_ID
JOIN Blood_Center bc ON bc.Center_ID=e.Center_ID;
GO

INSERT App_User(Username,Password_Hash,Salt,Full_Name,Role) VALUES('admin',0x518e3e177bb86fc37a3ec21c34e36b2b4b8a483d799beb77737b80594394ec7c2abcb0b2caf9b4b12463d30cfd232b7721e2cc7c6ea039423505a6bc0b3fccac,0x8b794c1380239cd01083560a1ca7ab40,N'System Administrator','Admin');
GO

CREATE TRIGGER trg_TempBreach ON Storage_Unit AFTER UPDATE AS
BEGIN
 IF NOT UPDATE(Current_Temp_C) RETURN;
 UPDATE b SET Current_Status='Quarantine'
 FROM Blood_Unit b JOIN inserted i ON i.Storage_Unit_ID=b.Storage_Unit_ID
 WHERE ABS(i.Current_Temp_C-i.Target_Temp_C)>2 AND b.Current_Status IN('Available','Reserved');
 UPDATE s SET Operational_Status=CASE WHEN ABS(i.Current_Temp_C-i.Target_Temp_C)>2 THEN 'Breach' ELSE 'Operational' END
 FROM Storage_Unit s JOIN inserted i ON i.Storage_Unit_ID=s.Storage_Unit_ID;
 INSERT Temperature_Log(Storage_Unit_ID,Temp_C,Breach)
 SELECT Storage_Unit_ID,Current_Temp_C,CASE WHEN ABS(Current_Temp_C-Target_Temp_C)>2 THEN 1 ELSE 0 END FROM inserted;
END
GO
