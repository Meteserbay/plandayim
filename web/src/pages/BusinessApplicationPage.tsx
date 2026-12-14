import Header from "../components/Header";
import Footer from "../components/Footer";
import { useEffect, useState, type FormEvent } from "react";
import { Link, useLocation, useSearchParams } from "react-router";
import { useAccount } from "../account/AccountContext";
import EmailVerificationNotice from "../components/EmailVerificationNotice";
import { createBusinessApplication } from "../api/businessApplications";
import { BusinessApplicationType } from "../types/businessApplication";
import { usePageMeta } from "../seo";
import BusinessClassificationFields, {
    emptyClassification,
} from "../components/BusinessClassificationFields";

function BusinessApplicationPage() {
    const [searchParams] = useSearchParams();
    const location = useLocation();
    const { account, isLoading: isAccountLoading } = useAccount();
    const needsVerification = Boolean(
        account?.emailVerificationRequired && !account.emailVerified
    );

    // Firma profilindeki "Bu işletme senin mi?" linkinden gelinirse
    // başvuru sahiplenme başvurusu olarak açılır.
    const claimBusinessId = Number(searchParams.get("isletme")) || null;
    const claimBusinessName = searchParams.get("ad") ?? "";
    const isClaim = claimBusinessId !== null;

    usePageMeta({
        title: isClaim ? "İşletmeni sahiplen" : "İşletmeni ekle",
        description:
            "İşletmeni Plandayım'a ücretsiz ekle, organizasyon hizmeti " +
            "arayan müşterilerin seni bulsun.",
    });

    const [businessName, setBusinessName] = useState(claimBusinessName);
    const [contactName, setContactName] = useState("");
    const [phoneNumber, setPhoneNumber] = useState("");
    const [email, setEmail] = useState("");
    const [message, setMessage] = useState("");
    const [classification, setClassification] = useState(emptyClassification);
    const [address, setAddress] = useState("");
    const [isSubmitting, setIsSubmitting] = useState(false);
    const [isSubmitted, setIsSubmitted] = useState(false);
    const [error, setError] = useState("");

    // Hesap bilgileri yüklenince ad ve e-posta boşsa otomatik doldurulur.
    useEffect(() => {
        if (!account) {
            return;
        }

        setContactName((current) => current || account.fullName);
        setEmail((current) => current || account.email);
    }, [account]);

    const returnQuery = encodeURIComponent(
        `${location.pathname}${location.search}`
    );

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setError("");

        if (!isClaim && classification.categoryIds.length === 0) {
            setError("Verdiğin hizmetlerden en az birini seçmelisin.");
            return;
        }

        try {
            setIsSubmitting(true);

            await createBusinessApplication({
                type: isClaim
                    ? BusinessApplicationType.ClaimBusiness
                    : BusinessApplicationType.AddBusiness,
                businessId: claimBusinessId,
                businessName,
                contactName,
                phoneNumber,
                email,
                message: message || null,
                ...(isClaim
                    ? {}
                    : {
                          cityId: Number(classification.cityId),
                          districtId: Number(classification.districtId),
                          categoryIds: classification.categoryIds,
                          primaryCategoryId: Number(
                              classification.primaryCategoryId
                          ),
                          serviceAreaDistrictIds: classification.serviceAreaIds,
                          address: address || null,
                      }),
            });

            setIsSubmitted(true);
        } catch (submitError) {
            setError(
                submitError instanceof Error
                    ? submitError.message
                    : "Başvuru gönderilemedi."
            );
        } finally {
            setIsSubmitting(false);
        }
    }

    return (
        <div className="page-shell">
            <Header />

            <section className="hero">
                <div className="hero-inner">
                    <h1 className="hero-title">
                        {isClaim
                            ? "İşletmeni sahiplen."
                            : "İşletmeni Plandayım'a ekle."}
                    </h1>

                    <p className="hero-subtitle">
                        {isClaim
                            ? "Profilin sana aitse bilgilerini bırak, ekibimiz doğrulama için seninle iletişime geçsin."
                            : "Hizmet arayan müşterilerin seni keşfetsin. Bilgilerini bırak, ekibimiz kısa sürede seninle iletişime geçsin."}
                    </p>
                </div>
            </section>

            <main className="application-container">
                {isAccountLoading ? (
                    <section className="detail-card application-success">
                        <p>Yükleniyor...</p>
                    </section>
                ) : !account ? (
                    <section className="detail-card application-success">
                        <h2>Önce hesabına giriş yap</h2>

                        <p>
                            Başvurun onaylandığında işletmen hesabına
                            bağlanır ve işletme panelinden istatistiklerini
                            görüp profilini yönetebilirsin.
                        </p>

                        <div className="action-row auth-actions">
                            <Link
                                to={`/hesap/kayit?donus=${returnQuery}`}
                                className="primary-action"
                            >
                                Hesap Oluştur
                            </Link>

                            <Link
                                to={`/hesap/giris?donus=${returnQuery}`}
                                className="secondary-action"
                            >
                                Giriş Yap
                            </Link>
                        </div>
                    </section>
                ) : isSubmitted ? (
                    <section className="detail-card application-success">
                        <h2>Başvurun alındı ✓</h2>

                        <p>
                            Teşekkürler! Başvurunu inceleyip en kısa sürede
                            seninle iletişime geçeceğiz. Onaylandığında
                            işletmen panelinde görünecek.
                        </p>

                        <Link to="/panel" className="primary-action">
                            Paneline git
                        </Link>
                    </section>
                ) : (
                    <>
                    <EmailVerificationNotice account={account} />
                    <form
                        className="detail-card application-form"
                        onSubmit={handleSubmit}
                    >
                        <div className="field">
                            <label htmlFor="businessName">İşletme adı</label>

                            <input
                                id="businessName"
                                value={businessName}
                                onChange={(event) =>
                                    setBusinessName(event.target.value)
                                }
                                readOnly={isClaim}
                                required
                                maxLength={200}
                            />
                        </div>

                        <div className="field">
                            <label htmlFor="contactName">Ad soyad</label>

                            <input
                                id="contactName"
                                value={contactName}
                                onChange={(event) =>
                                    setContactName(event.target.value)
                                }
                                autoComplete="name"
                                required
                                maxLength={150}
                            />
                        </div>

                        <div className="application-form-row">
                            <div className="field">
                                <label htmlFor="phoneNumber">Telefon</label>

                                <input
                                    id="phoneNumber"
                                    type="tel"
                                    value={phoneNumber}
                                    onChange={(event) =>
                                        setPhoneNumber(event.target.value)
                                    }
                                    placeholder="05XX XXX XX XX"
                                    autoComplete="tel"
                                    required
                                    maxLength={30}
                                />

                                {!isClaim && (
                                    <span className="field-hint">
                                        Onaylanırsa firma profilinde
                                        iletişim numarası olarak gösterilir.
                                    </span>
                                )}
                            </div>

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
                        </div>

                        {!isClaim && (
                            <>
                                <h2 className="application-section-title">
                                    İşletmenin bilgileri
                                </h2>

                                <BusinessClassificationFields
                                    idPrefix="application"
                                    value={classification}
                                    onChange={setClassification}
                                    labels={{
                                        categories: "Hangi hizmetleri veriyorsun?",
                                        primaryCategory: "En çok hangisiyle bilinmek istersin?",
                                        serviceAreas: "Başka hangi ilçelere hizmet veriyorsun?",
                                        serviceAreasHint: "(işletmenin bulunduğu ilçe otomatik eklenir)",
                                    }}
                                />

                                <div className="field">
                                    <label htmlFor="address">
                                        Adres (isteğe bağlı)
                                    </label>

                                    <input
                                        id="address"
                                        value={address}
                                        onChange={(event) =>
                                            setAddress(event.target.value)
                                        }
                                        autoComplete="street-address"
                                        maxLength={500}
                                    />

                                    <span className="field-hint">
                                        Onaylanırsa firma profilinde
                                        gösterilir.
                                    </span>
                                </div>
                            </>
                        )}

                        <div className="field">
                            <label htmlFor="message">
                                {isClaim
                                    ? "Mesajın (isteğe bağlı)"
                                    : "İşletmeni tanıt (isteğe bağlı)"}
                            </label>

                            <textarea
                                id="message"
                                value={message}
                                onChange={(event) =>
                                    setMessage(event.target.value)
                                }
                                rows={5}
                                maxLength={2000}
                                placeholder={
                                    isClaim
                                        ? "Profilin sana ait olduğunu nasıl doğrulayabiliriz?"
                                        : "Hizmetlerin, deneyimin, öne çıkan özelliklerin..."
                                }
                            />

                            {!isClaim && (
                                <span className="field-hint">
                                    Onaylanırsa firma profilinde açıklama
                                    olarak gösterilir.
                                </span>
                            )}
                        </div>

                        {error && (
                            <p className="form-error" role="alert">
                                {error}
                            </p>
                        )}

                        <p className="legal-notice">
                            Başvuruda verdiğin bilgiler{" "}
                            <Link to="/kvkk">KVKK Aydınlatma Metni</Link>
                            {" "}kapsamında işlenir.
                        </p>

                        <button
                            className="search-button"
                            type="submit"
                            disabled={isSubmitting || needsVerification}
                        >
                            {isSubmitting ? "Gönderiliyor..." : "Başvuruyu Gönder"}
                        </button>
                    </form>
                    </>
                )}
            </main>

            <Footer />
        </div>
    );
}

export default BusinessApplicationPage;
