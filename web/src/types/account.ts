export interface OwnedBusiness {
    id: number;
    name: string;
    slug: string;
}

export interface Account {
    id: number;
    fullName: string;
    email: string;
    businesses: OwnedBusiness[];
    emailVerified: boolean;
    // E-posta gönderimi açıksa true; doğrulanmamış hesap başvuru yapamaz.
    emailVerificationRequired: boolean;
}

export interface ChangeEmailResult {
    verificationSent: boolean;
    account: Account;
}
