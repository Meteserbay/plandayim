import { useEffect, useRef, useState, type FormEvent } from "react";
import { Link, useNavigate, useSearchParams } from "react-router";
import { confirmEmail, forgotPassword, resetPassword } from "../api/account";
import { useAccount } from "../account/AccountContext";
import { usePageMeta } from "../seo";

function errorMessage(error: unknown) {
    return error instanceof Error ? error.message : "Bir hata oluştu.";
}

// E-postadaki doğrulama / e-posta değişikliği linki buraya gelir.
export function ConfirmEmailPage() {
    usePageMeta({ title: "E-posta doğrulama", noIndex: true });
    const [searchParams] = useSearchParams();
    const { account, refresh } = useAccount();
    const token = searchParams.get("anahtar") ?? "";

    const [status, setStatus] = useState<"loading" | "done" | "error">(
        token ? "loading" : "error"
    );
    const [message, setMessage] = useState(
        token ? "" : "Link eksik ya da hatalı."
    );
    const [email, setEmail] = useState("");

    // Geliştirmede React efektleri iki kez çalıştırır; link tek kullanımlık
    // olduğu için istek yalnızca bir kez gönderilir.
    const sent = useRef(false);

    useEffect(() => {
        if (!token || sent.current) {
            return;
        }

        sent.current = true;

        confirmEmail(token)
            .then((confirmed) => {
                setEmail(confirmed.email);
                setStatus("done");
                // Giriş yapılmışsa paneldeki e-posta ve doğrulama durumu yenilenir.
                void refresh();
            })
            .catch((error) => {
                setMessage(errorMessage(error));
                setStatus("error");
            });
    }, [token, refresh]);

    return (
        <div className="admin-login-page">
            <section className="detail-card admin-login-card">
                <Link to="/" className="brand">
                    Plandayım
                </Link>

                {status === "loading" && <p>Doğrulanıyor...</p>}

                {status === "done" && (
                    <>
                        <h1>E-postan doğrulandı ✓</h1>
                        <p className="admin-muted">
                            {email} adresi hesabına bağlandı.
                        </p>
                        <Link
                            to={account ? "/panel" : "/hesap/giris"}
                            className="search-button auth-link-button"
                        >
                            {account ? "Paneline git" : "Giriş yap"}
                        </Link>
                    </>
                )}

                {status === "error" && (
                    <>
                        <h1>Doğrulanamadı</h1>
                        <p className="form-error" role="alert">
                            {message}
                        </p>
                        <p className="admin-muted">
                            Yeni bir doğrulama linkini panelinden
                            isteyebilirsin.
                        </p>
                        <Link
                            to="/panel"
                            className="search-button auth-link-button"
                        >
                            Paneline git
                        </Link>
                    </>
                )}
            </section>
        </div>
    );
}

export function ForgotPasswordPage() {
    usePageMeta({ title: "Şifremi unuttum", noIndex: true });
    const [email, setEmail] = useState("");
    const [isSubmitting, setIsSubmitting] = useState(false);
    const [isSent, setIsSent] = useState(false);
    const [error, setError] = useState("");

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setError("");

        try {
            setIsSubmitting(true);
            await forgotPassword(email);
            setIsSent(true);
        } catch (submitError) {
            setError(errorMessage(submitError));
        } finally {
            setIsSubmitting(false);
        }
    }

    return (
        <div className="admin-login-page">
            <form
                className="detail-card admin-login-card"
                onSubmit={handleSubmit}
            >
                <Link to="/" className="brand">
                    Plandayım
                </Link>

                <div>
                    <h1>Şifremi unuttum</h1>
                    <p className="admin-muted">
                        Hesabının e-posta adresini yaz, şifreni yenilemen için
                        bir link gönderelim.
                    </p>
                </div>

                {isSent ? (
                    <p className="form-success" role="status">
                        Bu adrese ait bir hesap varsa şifre yenileme linki
                        gönderildi. Gelen kutunu (ve gereksiz klasörünü)
                        kontrol et. Link 1 saat geçerlidir.
                    </p>
                ) : (
                    <>
                        <div className="field">
                            <label htmlFor="email">E-posta</label>
                            <input
                                id="email"
                                type="email"
                                value={email}
                                onChange={(event) =>
                                    setEmail(event.target.value)
                                }
                                autoComplete="email"
                                required
                                maxLength={254}
                            />
                        </div>

                        {error && (
                            <p className="form-error" role="alert">
                                {error}
                            </p>
                        )}

                        <button
                            className="search-button"
                            type="submit"
                            disabled={isSubmitting}
                        >
                            {isSubmitting ? "Lütfen bekle..." : "Link gönder"}
                        </button>
                    </>
                )}

                <p className="auth-switch">
                    <Link to="/hesap/giris">Girişe dön</Link>
                </p>
            </form>
        </div>
    );
}

export function ResetPasswordPage() {
    usePageMeta({ title: "Yeni şifre", noIndex: true });
    const navigate = useNavigate();
    const [searchParams] = useSearchParams();
    const { setAccount } = useAccount();
    const token = searchParams.get("anahtar") ?? "";

    const [password, setPassword] = useState("");
    const [passwordAgain, setPasswordAgain] = useState("");
    const [isSubmitting, setIsSubmitting] = useState(false);
    const [error, setError] = useState(
        token ? "" : "Link eksik ya da hatalı. Yeni bir link iste."
    );

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setError("");

        if (password !== passwordAgain) {
            setError("Şifreler aynı değil.");
            return;
        }

        try {
            setIsSubmitting(true);
            setAccount(await resetPassword(token, password));
            navigate("/panel", { replace: true });
        } catch (submitError) {
            setError(errorMessage(submitError));
        } finally {
            setIsSubmitting(false);
        }
    }

    return (
        <div className="admin-login-page">
            <form
                className="detail-card admin-login-card"
                onSubmit={handleSubmit}
            >
                <Link to="/" className="brand">
                    Plandayım
                </Link>

                <div>
                    <h1>Yeni şifre belirle</h1>
                </div>

                <div className="field">
                    <label htmlFor="password">Yeni şifre</label>
                    <input
                        id="password"
                        type="password"
                        value={password}
                        onChange={(event) => setPassword(event.target.value)}
                        autoComplete="new-password"
                        required
                        minLength={8}
                        maxLength={128}
                    />
                    <span className="field-hint">En az 8 karakter.</span>
                </div>

                <div className="field">
                    <label htmlFor="passwordAgain">Yeni şifre (tekrar)</label>
                    <input
                        id="passwordAgain"
                        type="password"
                        value={passwordAgain}
                        onChange={(event) =>
                            setPasswordAgain(event.target.value)
                        }
                        autoComplete="new-password"
                        required
                        minLength={8}
                        maxLength={128}
                    />
                </div>

                {error && (
                    <p className="form-error" role="alert">
                        {error}
                    </p>
                )}

                <button
                    className="search-button"
                    type="submit"
                    disabled={isSubmitting || !token}
                >
                    {isSubmitting ? "Lütfen bekle..." : "Şifremi kaydet"}
                </button>

                <p className="auth-switch">
                    <Link to="/hesap/sifremi-unuttum">Yeni link iste</Link>
                </p>
            </form>
        </div>
    );
}
