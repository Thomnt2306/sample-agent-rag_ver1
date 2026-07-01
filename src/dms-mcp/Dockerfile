# =============================================================================
# dms-mcp Dockerfile — Python 3.11 slim
# =============================================================================
FROM python:3.11-slim

WORKDIR /app

# Install dependencies first for layer caching
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

# Copy application source
COPY . .

EXPOSE 8011

ENV DMS_ENGINE_URL=http://dms-engine:8080
ENV MCP_PORT=8011

CMD ["python", "main.py", "--transport", "streamable-http"]
