import { useState, type FormEvent } from "react";
import {
    changeEmail,
    changePassword,
    updateAccountProfile,
} from "../../api/account";
import { useAccount } from "../../account/AccountContext";
import type { Account } from "../../types/account";

function errorMessage(error: unknown) {
    return error instanceof Error ? error.message : "Bir hata oluştu.";
}

interface Feedback {
    type: "success" | "error";
    text: string;
}

function FeedbackLine({ feedback }: { feedback: Feedback | null }) {
    if (!feedback) {
        return null;
    }

    return (
        <p
            className={feedback.type === "success" ? "form-success" : "form-error"}
            role={feedback.type === "success" ? "status" : "alert"}
        >
            {feedback.text}
        </p>
    );
}

// Panelde hesabın adını, giriş e-postasını ve şifresini değiştirme.
function AccountSettings({ account }: { account: Account }) {
    const { setAccount } = useAccount();

    const [fullName, setFullName] = useState(account.fullName);
    const [nameFeedback, setNameFeedback] = useState<Feedback | null>(null);

    const [newEmail, setNewEmail] = useState("");
    const [emailPassword, setEmailPassword] = useState("");
    const [emailFeedback, setEmailFeedback] = useState<Feedback | null>(null);

    const [currentPassword, setCurrentPassword] = useState("");
    const [newPassword, setNewPassword] = useState("");
    const [passwordFeedback, setPasswordFeedback] = useState<Feedback | null>(
        null
    );

    const [busy, setBusy] = useState<"" | "name" | "email" | "password">("");

    async function handleName(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setNameFeedback(null);

        try {
            setBusy("name");
            setAccount(await updateAccountProfile(fullName));
            setNameFeedback({ type: "success", text: "Adın kaydedildi." });
        } catch (error) {
            setNameFeedback({ type: "error", text: errorMessage(error) });
        } finally {
            setBusy("");
        }
    }

    async function handleEmail(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setEmailFeedback(null);

        try {
            setBusy("email");
            const result = await changeEmail(newEmail, emailPassword);
            setAccount(result.account);
            setEmailFeedback({
                type: "success",
                text: result.verificationSent
                    ? `${newEmail} adresine onay linki gönderdik. Linke tıkladığında giriş e-postan değişecek.`
                    : "Giriş e-postan değiştirildi.",
            });
            setNewEmail("");
            setEmailPassword("");
        } catch (error) {
            setEmailFeedback({ type: "error", text: errorMessage(error) });
        } finally {
            setBusy("");
        }
    }

    async function handlePassword(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setPasswordFeedback(null);

        try {
            setBusy("password");
            await changePassword(currentPassword, newPassword);
            setPasswordFeedback({
                type: "success",
                text: "Şifren değiştirildi.",
            });
            setCurrentPassword("");
            setNewPassword("");
        } catch (error) {
            setPasswordFeedback({ type: "error", text: errorMessage(error) });
        } finally {
            setBusy("");
        }
    }

    return (
        <section className="owner-section">
            <h2>Hesap ayarları</h2>

            <div className="account-settings">
                <form className="detail-card account-settings-card" onSubmit={handleName}>
                    <h3>Ad soyad</h3>

                    <div className="field">
                        <label htmlFor="accountFullName">Ad soyad</label>
                        <input
                            id="accountFullName"
                            value={fullName}
                            onChange={(event) => setFullName(event.target.value)}
                            autoComplete="name"
                            required
                            maxLength={150}
                        />
                    </div>

                    <FeedbackLine feedback={nameFeedback} />

                    <button
                        type="submit"
                        className="admin-button"
                        disabled={busy !== "" || fullName.trim() === account.fullName}
                    >
                        Kaydet
                    </button>
                </form>

                <form className="detail-card account-settings-card" onSubmit={handleEmail}>
                    <h3>Giriş e-postası</h3>

                    <p className="admin-muted">
                        Şu an: <strong>{account.email}</strong>
                        {account.emailVerified ? " ✓ doğrulandı" : ""}
                    </p>

                    <div className="field">
                        <label htmlFor="accountNewEmail">Yeni e-posta</label>
                        <input
                            id="accountNewEmail"
                            type="email"
                            value={newEmail}
                            onChange={(event) => setNewEmail(event.target.value)}
                            autoComplete="email"
                            required
                            maxLength={254}
                        />
                    </div>

                    <div className="field">
                        <label htmlFor="accountEmailPassword">Mevcut şifren</label>
                        <input
                            id="accountEmailPassword"
                            type="password"
                            value={emailPassword}
                            onChange={(event) => setEmailPassword(event.target.value)}
                            autoComplete="current-password"
                            required
                            maxLength={128}
                        />
                    </div>

                    <FeedbackLine feedback={emailFeedback} />

                    <button type="submit" className="admin-button" disabled={busy !== ""}>
                        E-postayı değiştir
                    </button>
                </form>

                <form className="detail-card account-settings-card" onSubmit={handlePassword}>
                    <h3>Şifre</h3>

                    <div className="field">
                        <label htmlFor="accountCurrentPassword">Mevcut şifre</label>
                        <input
                            id="accountCurrentPassword"
                            type="password"
                            value={currentPassword}
                            onChange={(event) => setCurrentPassword(event.target.value)}
                            autoComplete="current-password"
                            required
                            maxLength={128}
                        />
                    </div>

                    <div className="field">
                        <label htmlFor="accountNewPassword">Yeni şifre</label>
                        <input
                            id="accountNewPassword"
                            type="password"
                            value={newPassword}
                            onChange={(event) => setNewPassword(event.target.value)}
                            autoComplete="new-password"
                            required
                            minLength={8}
                            maxLength={128}
                        />
                        <span className="field-hint">En az 8 karakter.</span>
                    </div>

                    <FeedbackLine feedback={passwordFeedback} />

                    <button type="submit" className="admin-button" disabled={busy !== ""}>
                        Şifreyi değiştir
                    </button>
                </form>
            </div>
        </section>
    );
}

export default AccountSettings;
