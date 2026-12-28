USE HemoLinkApp;
GO
IF NOT EXISTS (SELECT 1 FROM Storage_Unit WHERE Center_ID=2 AND Unit_Type=N'Platelet Agitator')
    INSERT Storage_Unit(Center_ID,Unit_Type,Target_Temp_C,Current_Temp_C,Max_Bag_Capacity,Operational_Status)
    VALUES(2,N'Platelet Agitator',22,22,80,'Operational');
IF NOT EXISTS (SELECT 1 FROM Storage_Unit WHERE Center_ID=2 AND Unit_Type=N'Ultra-Low Freezer')
    INSERT Storage_Unit(Center_ID,Unit_Type,Target_Temp_C,Current_Temp_C,Max_Bag_Capacity,Operational_Status)
    VALUES(2,N'Ultra-Low Freezer',-30,-29,180,'Operational');
IF NOT EXISTS (SELECT 1 FROM Storage_Unit WHERE Center_ID=3 AND Unit_Type=N'Platelet Agitator')
    INSERT Storage_Unit(Center_ID,Unit_Type,Target_Temp_C,Current_Temp_C,Max_Bag_Capacity,Operational_Status)
    VALUES(3,N'Platelet Agitator',22,22,70,'Operational');
IF NOT EXISTS (SELECT 1 FROM Storage_Unit WHERE Center_ID=3 AND Unit_Type=N'Ultra-Low Freezer')
    INSERT Storage_Unit(Center_ID,Unit_Type,Target_Temp_C,Current_Temp_C,Max_Bag_Capacity,Operational_Status)
    VALUES(3,N'Ultra-Low Freezer',-30,-29,150,'Operational');
GO
