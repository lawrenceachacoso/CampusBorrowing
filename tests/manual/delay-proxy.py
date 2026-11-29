#!/usr/bin/env python3
"""Small local-only forwarding proxy for the supervised MA6-01 delay check."""

import argparse
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.error import HTTPError, URLError
from urllib.request import Request, urlopen


class DelayedProxy(BaseHTTPRequestHandler):
    upstream = "http://127.0.0.1:5080"
    delay_seconds = 4.0
    protocol_version = "HTTP/1.1"

    def do_GET(self):
        self.forward()

    def do_POST(self):
        self.forward()

    def do_PUT(self):
        self.forward()

    def do_PATCH(self):
        self.forward()

    def do_DELETE(self):
        self.forward()

    def read_request_body(self):
        transfer_encoding = self.headers.get("Transfer-Encoding", "").lower()
        if "chunked" in transfer_encoding:
            body = bytearray()
            while True:
                line = self.rfile.readline()
                if not line:
                    raise ConnectionError("Client closed before the chunked request body was complete.")
                size = int(line.split(b";", 1)[0].strip(), 16)
                if size == 0:
                    while self.rfile.readline().strip():
                        pass  # Consume optional chunk trailers.
                    return bytes(body)
                chunk = self.rfile.read(size)
                if len(chunk) != size:
                    raise ConnectionError("Client closed before the chunked request body was complete.")
                body.extend(chunk)
                if self.rfile.read(2) != b"\r\n":
                    raise ConnectionError("Malformed chunked request body.")

        content_length = int(self.headers.get("Content-Length", "0"))
        body = self.rfile.read(content_length)
        if len(body) != content_length:
            raise ConnectionError("Client closed before the request body was complete.")
        return body

    def forward(self):
        body = self.read_request_body()
        headers = {k: v for k, v in self.headers.items() if k.lower() not in {"host", "connection", "content-length", "transfer-encoding"}}
        request = Request(self.upstream + self.path, data=body or None, headers=headers, method=self.command)
        time.sleep(self.delay_seconds)
        try:
            with urlopen(request, timeout=20) as response:
                status, response_headers, payload = response.status, response.headers, response.read()
        except HTTPError as response:
            status, response_headers, payload = response.code, response.headers, response.read()
        except URLError as error:
            status, response_headers = 502, {"Content-Type": "text/plain; charset=utf-8"}
            payload = f"Local test proxy could not reach API: {error.reason}".encode()
        self.send_response(status)
        for name in ("Content-Type", "Location", "Cache-Control"):
            if name in response_headers:
                self.send_header(name, response_headers[name])
        self.send_header("Content-Length", str(len(payload)))
        self.end_headers()
        self.wfile.write(payload)

    def log_message(self, fmt, *args):
        print("MA6 proxy:", fmt % args)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--listen", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=5081)
    parser.add_argument("--upstream", default="http://127.0.0.1:5080")
    parser.add_argument("--delay-seconds", type=float, default=4.0)
    args = parser.parse_args()
    DelayedProxy.upstream = args.upstream.rstrip("/")
    DelayedProxy.delay_seconds = args.delay_seconds
    server = ThreadingHTTPServer((args.listen, args.port), DelayedProxy)
    print(f"Lab 6 delay proxy on http://{args.listen}:{args.port} -> {DelayedProxy.upstream} (delay {args.delay_seconds}s)")
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        print("Stopping Lab 6 delay proxy")
    finally:
        server.server_close()


if __name__ == "__main__":
    main()
