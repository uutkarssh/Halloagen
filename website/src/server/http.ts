import { NextResponse } from "next/server";

export function jsonError(message: string, code: string, status: number) {
  return NextResponse.json({ error: message, code }, { status });
}

export function jsonOk(data: Record<string, unknown>, init?: ResponseInit) {
  return NextResponse.json({ ok: true, ...data }, { ...init, headers: { "Cache-Control": "no-store", ...(init?.headers || {}) } });
}
