import type { Account, ChangeEmailResult } from "../types/account";
import { readProblemMessage } from "./problem";
import { API_BASE_URL } from "./config";

const tooManyRequestsMessage =
    "Çok fazla deneme yaptın. Bir dakika sonra tekrar dene.";

async function sendAccountRequest(
    method: "POST" | "PUT",
    path: string,
    body: unknown,
    fallbackError: string
): Promise<Response> {
    const response = await fetch(`${API_BASE_URL}/api/account/${path}`, {
        method,
        // Oturum çerezinin kaydedilmesi ve gönderilmesi için gerekli.
        credentials: "include",
        headers: {
            "Content-Type": "application/json",
        },
        body: JSON.stringify(body),
    });

    if (response.status === 429) {
        throw new Error(tooManyRequestsMessage);
    }

    if (!response.ok) {
        throw new Error(await readProblemMessage(response, fallbackError));
    }

    return response;
}

async function postAccount(
    path: string,
    body: unknown,
    fallbackError: string
): Promise<Account> {
    const response = await sendAccountRequest("POST", path, body, fallbackError);
    return response.json();
}

export async function updateAccountProfile(fullName: string): Promise<Account> {
    const response = await sendAccountRequest(
        "PUT",
        "profile",
        { fullName },
        "Bilgiler kaydedilemedi."
    );
    return response.json();
}

export async function changeEmail(
    newEmail: string,
    currentPassword: string
): Promise<ChangeEmailResult> {
    const response = await sendAccountRequest(
        "POST",
        "email",
        { newEmail, currentPassword },
        "E-posta değiştirilemedi."
    );
    return response.json();
}

export async function changePassword(
    currentPassword: string,
    newPassword: string
): Promise<void> {
    await sendAccountRequest(
        "POST",
        "password",
        { currentPassword, newPassword },
        "Şifre değiştirilemedi."
    );
}

export async function sendVerificationEmail(): Promise<void> {
    await sendAccountRequest(
        "POST",
        "verification-email",
        {},
        "Doğrulama e-postası gönderilemedi."
    );
}

export function confirmEmail(token: string): Promise<Account> {
    return postAccount("confirm-email", { token }, "E-posta doğrulanamadı.");
}

export async function forgotPassword(email: string): Promise<void> {
    await sendAccountRequest(
        "POST",
        "forgot-password",
        { email },
        "İstek gönderilemedi."
    );
}

export function resetPassword(
    token: string,
    newPassword: string
): Promise<Account> {
    return postAccount(
        "reset-password",
        { token, newPassword },
        "Şifre yenilenemedi."
    );
}

export function register(
    fullName: string,
    email: string,
    password: string
): Promise<Account> {
    return postAccount(
        "register",
        { fullName, email, password },
        "Hesap oluşturulamadı."
    );
}

export function login(email: string, password: string): Promise<Account> {
    return postAccount("login", { email, password }, "Giriş yapılamadı.");
}

export async function logout(): Promise<void> {
    await fetch(`${API_BASE_URL}/api/account/logout`, {
        method: "POST",
        credentials: "include",
    });
}

// Giriş yapılmamışsa null döner.
export async function getCurrentAccount(): Promise<Account | null> {
    const response = await fetch(`${API_BASE_URL}/api/account/me`, {
        credentials: "include",
    });

    if (response.status === 401) {
        return null;
    }

    if (!response.ok) {
        throw new Error("Hesap bilgisi alınamadı.");
    }

    return response.json();
}
