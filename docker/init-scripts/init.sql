-- Initialize database schema
-- Note: EF Core migrations will handle actual schema creation

-- Create extensions
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Grant permissions
GRANT ALL PRIVILEGES ON DATABASE orderservice TO postgres;
