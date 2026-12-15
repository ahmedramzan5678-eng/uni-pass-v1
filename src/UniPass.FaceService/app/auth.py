import hmac

from flask import request, jsonify

from app.config import SERVICE_AUTH_KEY


def require_service_auth():
    def decorator(view_function):

        def wrapped(*args, **kwargs):
            if not SERVICE_AUTH_KEY or not SERVICE_AUTH_KEY.strip():
                return jsonify({
                    "error": "Service authentication is not configured."
                }), 503

            supplied_key = request.headers.get(
                "X-UniPass-Service-Key", ""
            )

            if not hmac.compare_digest(
                supplied_key.encode("utf-8"),
                SERVICE_AUTH_KEY.encode("utf-8")
            ):
                return jsonify({
                    "error": "Unauthorized service request."
                }), 401

            return view_function(*args, **kwargs)

        wrapped.__name__ = view_function.__name__
        return wrapped

    return decorator

