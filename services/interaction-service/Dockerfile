# Build stage
FROM golang:alpine AS builder

WORKDIR /app

# Non-root user setup for scratch runtime
RUN adduser -D -u 10001 -g "" -s "/sbin/nologin" -h "/nonexistent" appuser

# Install CA certificates & tzdata in builder
RUN apk --no-cache add ca-certificates tzdata

# Layer caching: dependencies first
COPY go.mod go.sum* ./
RUN go mod download

# Copy source code and build statically linked binary with stripped symbols
COPY . .
RUN CGO_ENABLED=0 GOOS=linux GOARCH=amd64 go build -ldflags="-s -w" -trimpath -o /app/main ./cmd/api/main.go

# Runtime stage: Scratch (0-byte base image)
FROM scratch

# Import user credentials and certificates
COPY --from=builder /etc/passwd /etc/passwd
COPY --from=builder /etc/group /etc/group
COPY --from=builder /etc/ssl/certs/ca-certificates.crt /etc/ssl/certs/
COPY --from=builder /usr/share/zoneinfo /usr/share/zoneinfo

# Copy application binary
COPY --from=builder --chown=10001:10001 /app/main /main

# Drop root privilege
USER 10001:10001

EXPOSE 8080

# Exec Form ENTRYPOINT for PID 1 signal handling & graceful shutdown
ENTRYPOINT ["/main"]
