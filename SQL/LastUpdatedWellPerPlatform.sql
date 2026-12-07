SELECT 
    p.UniqueName AS PlatformName,
    w.Id,
    w.PlatformId,
    w.UniqueName,
    w.Latitude,
    w.Longitude,
    w.CreatedAt,
    w.UpdatedAt
FROM Platforms p
JOIN (
    SELECT *,
           ROW_NUMBER() OVER (PARTITION BY PlatformId ORDER BY UpdatedAt DESC) AS rn
    FROM Wells
) w ON w.PlatformId = p.Id AND w.rn = 1
ORDER BY p.Id;