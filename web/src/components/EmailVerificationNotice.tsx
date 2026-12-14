import { useState } from "react";
import { sendVerificationEmail } from "../api/account";
import type { Account } from "../types/account";

// Hesabın e-postası doğrulanmamışsa uyarı ve "yeniden gönder" butonu.
function EmailVerificationNotice({ account }: { account: Account }) {
    const [state, setState] = useState<"idle" | "sending" | "sent">("idle");
    const [error, setError] = useState("");

    if (account.emailVerified || !account.emailVerificationRequired) {
        return null;
    }

    async function handleResend() {
        setError("");

        try {
            setState("sending");
            await sendVerificationEmail();
            setState("sent");
        } catch (resendError) {
            setError(
                resendError instanceof Error
                    ? resendError.message
                    : "Bir hata oluştu."
            );
            setState("idle");
        }
    }

    return (
        <div className="detail-card verification-notice" role="status">
            <div>
                <strong>E-posta adresini doğrula</strong>
                <p>
                    <b>{account.email}</b> adresine bir doğrulama linki
                    gönderdik. Linke tıklamadan işletme başvurusu
                    yapamazsın. Gelen kutunda yoksa gereksiz (spam)
                    klasörüne bak.
                </p>
                {state === "sent" && (
                    <p className="form-success">Yeni link gönderildi.</p>
                )}
                {error && (
                    <p className="form-error" role="alert">
                        {error}
                    </p>
                )}
            </div>

            <button
                type="button"
                className="admin-button"
                onClick={handleResend}
                disabled={state !== "idle"}
            >
                {state === "sending" ? "Gönderiliyor..." : "Linki yeniden gönder"}
            </button>
        </div>
    );
}

export default EmailVerificationNotice;
