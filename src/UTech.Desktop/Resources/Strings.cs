using System.Globalization;
using System.Resources;

namespace UTech.Desktop.Resources;

public static class Strings
{
    private static readonly ResourceManager ResourceManager = new(
        "UTech.Desktop.Resources.Strings",
        typeof(Strings).Assembly);

    public static string ApplicationName => GetString(nameof(ApplicationName));

    public static string AnotherInstanceRunning => GetString(nameof(AnotherInstanceRunning));

    public static string StartupFailed => GetString(nameof(StartupFailed));

    public static string UnexpectedError => GetString(nameof(UnexpectedError));

    public static string AuthenticationInvalidCredentials => GetString(nameof(AuthenticationInvalidCredentials));

    public static string AuthenticationInactiveAccount => GetString(nameof(AuthenticationInactiveAccount));

    public static string AuthenticationLockedAccount => GetString(nameof(AuthenticationLockedAccount));

    public static string AuthenticationCapsLock => GetString(nameof(AuthenticationCapsLock));

    public static string AuthenticationSetupSuccess => GetString(nameof(AuthenticationSetupSuccess));

    public static string AuthenticationRequiredField => GetString(nameof(AuthenticationRequiredField));

    public static string AuthenticationCheckMark => GetString(nameof(AuthenticationCheckMark));

    public static string SetupTitle => GetString(nameof(SetupTitle));

    public static string ShopName => GetString(nameof(ShopName));

    public static string ShopAddress => GetString(nameof(ShopAddress));

    public static string ShopPhone => GetString(nameof(ShopPhone));

    public static string ShopNif => GetString(nameof(ShopNif));

    public static string ShopStat => GetString(nameof(ShopStat));

    public static string OwnerUsername => GetString(nameof(OwnerUsername));

    public static string OwnerDisplayName => GetString(nameof(OwnerDisplayName));

    public static string Password => GetString(nameof(Password));

    public static string ShowPassword => GetString(nameof(ShowPassword));

    public static string HidePassword => GetString(nameof(HidePassword));

    public static string ConfirmPassword => GetString(nameof(ConfirmPassword));

    public static string CreateOwner => GetString(nameof(CreateOwner));

    public static string SetupWelcome => GetString(nameof(SetupWelcome));

    public static string SetupStepOneOfTwo => GetString(nameof(SetupStepOneOfTwo));

    public static string SetupStepTwoOfTwo => GetString(nameof(SetupStepTwoOfTwo));

    public static string SetupShopSection => GetString(nameof(SetupShopSection));

    public static string SetupOwnerSection => GetString(nameof(SetupOwnerSection));

    public static string SetupShopNameRequiredLabel => GetString(nameof(SetupShopNameRequiredLabel));

    public static string SetupOwnerUsernameLabel => GetString(nameof(SetupOwnerUsernameLabel));

    public static string SetupOwnerDisplayNameLabel => GetString(nameof(SetupOwnerDisplayNameLabel));

    public static string SetupPasswordRequiredLabel => GetString(nameof(SetupPasswordRequiredLabel));

    public static string SetupPasswordConfirmationRequiredLabel =>
        GetString(nameof(SetupPasswordConfirmationRequiredLabel));

    public static string SetupOptionalNif => GetString(nameof(SetupOptionalNif));

    public static string SetupOptionalStat => GetString(nameof(SetupOptionalStat));

    public static string SetupOptionalTaxIdHint => GetString(nameof(SetupOptionalTaxIdHint));

    public static string SetupUsernameHint => GetString(nameof(SetupUsernameHint));

    public static string SetupPasswordMinimum => GetString(nameof(SetupPasswordMinimum));

    public static string SetupPasswordsMatch => GetString(nameof(SetupPasswordsMatch));

    public static string SetupPasswordsDoNotMatch => GetString(nameof(SetupPasswordsDoNotMatch));

    public static string SetupNext => GetString(nameof(SetupNext));

    public static string SetupPrevious => GetString(nameof(SetupPrevious));

    public static string SetupShopNameError => GetString(nameof(SetupShopNameError));

    public static string SetupUsernameError => GetString(nameof(SetupUsernameError));

    public static string SetupDisplayNameError => GetString(nameof(SetupDisplayNameError));

    public static string SetupPasswordError => GetString(nameof(SetupPasswordError));

    public static string SetupPasswordConfirmationError => GetString(nameof(SetupPasswordConfirmationError));

    public static string SetupValidationSummary => GetString(nameof(SetupValidationSummary));

    public static string LoginTitle => GetString(nameof(LoginTitle));

    public static string Username => GetString(nameof(Username));

    public static string SignIn => GetString(nameof(SignIn));

    public static string SessionTitle => GetString(nameof(SessionTitle));

    public static string NavDashboard => GetString(nameof(NavDashboard));

    public static string NavReports => GetString(nameof(NavReports));

    public static string NavCashier => GetString(nameof(NavCashier));

    public static string NavCashJournal => GetString(nameof(NavCashJournal));

    public static string NavSales => GetString(nameof(NavSales));

    public static string NavCashSessions => GetString(nameof(NavCashSessions));

    public static string NavProducts => GetString(nameof(NavProducts));

    public static string NavStock => GetString(nameof(NavStock));

    public static string NavUsers => GetString(nameof(NavUsers));

    public static string NavReferenceData => GetString(nameof(NavReferenceData));

    public static string NavSettings => GetString(nameof(NavSettings));

    public static string NavAudit => GetString(nameof(NavAudit));

    public static string NavGroupSales => GetString(nameof(NavGroupSales));

    public static string NavGroupManagement => GetString(nameof(NavGroupManagement));

    public static string NavGroupCatalog => GetString(nameof(NavGroupCatalog));

    public static string NavGroupAdministration => GetString(nameof(NavGroupAdministration));

    public static string SignOut => GetString(nameof(SignOut));

    public static string All => GetString(nameof(All));

    public static string ShellCashClosed => GetString(nameof(ShellCashClosed));

    public static string ShellCashOpen => GetString(nameof(ShellCashOpen));

    public static string ShellCashOpenWithoutTime => GetString(nameof(ShellCashOpenWithoutTime));

    public static string ShellCashOpenPrevious => GetString(nameof(ShellCashOpenPrevious));

    public static string LockScreen => GetString(nameof(LockScreen));

    public static string OwnerRole => GetString(nameof(OwnerRole));

    public static string SellerRole => GetString(nameof(SellerRole));

    public static string AccountActive => GetString(nameof(AccountActive));

    public static string AccountInactive => GetString(nameof(AccountInactive));

    public static string UserManagementTitle => GetString(nameof(UserManagementTitle));

    public static string NewAccountUsername => GetString(nameof(NewAccountUsername));

    public static string NewAccountDisplayName => GetString(nameof(NewAccountDisplayName));

    public static string NewAccountPassword => GetString(nameof(NewAccountPassword));

    public static string NewAccountRole => GetString(nameof(NewAccountRole));

    public static string CreateAccount => GetString(nameof(CreateAccount));

    public static string SelectedAccount => GetString(nameof(SelectedAccount));

    public static string NewAccountTitle => GetString(nameof(NewAccountTitle));

    public static string AccountRole => GetString(nameof(AccountRole));

    public static string ApplyAccountRole => GetString(nameof(ApplyAccountRole));

    public static string TemporaryPassword => GetString(nameof(TemporaryPassword));

    public static string ResetPassword => GetString(nameof(ResetPassword));

    public static string ConfirmDeactivation => GetString(nameof(ConfirmDeactivation));

    public static string DeactivateAccount => GetString(nameof(DeactivateAccount));

    public static string PasswordChangeRequiredTitle => GetString(nameof(PasswordChangeRequiredTitle));

    public static string NewPassword => GetString(nameof(NewPassword));

    public static string ChangePassword => GetString(nameof(ChangePassword));

    public static string PasswordMismatch => GetString(nameof(PasswordMismatch));

    public static string ReferenceDataTitle => GetString(nameof(ReferenceDataTitle));

    public static string CategoriesTitle => GetString(nameof(CategoriesTitle));

    public static string SizesTitle => GetString(nameof(SizesTitle));

    public static string ColorsTitle => GetString(nameof(ColorsTitle));

    public static string PaymentMethodsTitle => GetString(nameof(PaymentMethodsTitle));

    public static string Code => GetString(nameof(Code));

    public static string Name => GetString(nameof(Name));

    public static string SizeScale => GetString(nameof(SizeScale));

    public static string Label => GetString(nameof(Label));

    public static string Order => GetString(nameof(Order));

    public static string Active => GetString(nameof(Active));

    public static string HexColor => GetString(nameof(HexColor));

    public static string Cash => GetString(nameof(Cash));

    public static string ReferenceRequired => GetString(nameof(ReferenceRequired));

    public static string NewItem => GetString(nameof(NewItem));

    public static string SaveItem => GetString(nameof(SaveItem));

    public static string ProductCreationTitle => GetString(nameof(ProductCreationTitle));

    public static string ProductCreationStepStatus => GetString(nameof(ProductCreationStepStatus));

    public static string ProductStepIdentity => GetString(nameof(ProductStepIdentity));

    public static string ProductStepPrices => GetString(nameof(ProductStepPrices));

    public static string ProductStepImage => GetString(nameof(ProductStepImage));

    public static string ProductStepVariants => GetString(nameof(ProductStepVariants));

    public static string ProductPreviousStep => GetString(nameof(ProductPreviousStep));

    public static string ProductNextStep => GetString(nameof(ProductNextStep));

    public static string ProductCreateAnother => GetString(nameof(ProductCreateAnother));

    public static string ProductReturnToCatalog => GetString(nameof(ProductReturnToCatalog));

    public static string ProductInitialStockZero => GetString(nameof(ProductInitialStockZero));

    public static string ProductCodeLabel => GetString(nameof(ProductCodeLabel));

    public static string ProductCreatedVariants => GetString(nameof(ProductCreatedVariants));

    public static string ProductName => GetString(nameof(ProductName));

    public static string ProductDescription => GetString(nameof(ProductDescription));

    public static string ProductCategory => GetString(nameof(ProductCategory));

    public static string ProductGender => GetString(nameof(ProductGender));

    public static string Men => GetString(nameof(Men));

    public static string Women => GetString(nameof(Women));

    public static string Unisex => GetString(nameof(Unisex));

    public static string SalePrice => GetString(nameof(SalePrice));

    public static string WholesalePrice => GetString(nameof(WholesalePrice));

    public static string WholesalePriceThreshold => GetString(nameof(WholesalePriceThreshold));

    public static string CostPrice => GetString(nameof(CostPrice));

    public static string ProductImage => GetString(nameof(ProductImage));

    public static string ChooseProductImage => GetString(nameof(ChooseProductImage));

    public static string ClearProductImage => GetString(nameof(ClearProductImage));

    public static string ProductImageDialogTitle => GetString(nameof(ProductImageDialogTitle));

    public static string ProductImageFileFilter => GetString(nameof(ProductImageFileFilter));

    public static string ProductImageInvalid => GetString(nameof(ProductImageInvalid));

    public static string ProductImageStorageFailed => GetString(nameof(ProductImageStorageFailed));

    public static string ChooseColors => GetString(nameof(ChooseColors));

    public static string ChooseSizes => GetString(nameof(ChooseSizes));

    public static string CreateProduct => GetString(nameof(CreateProduct));

    public static string ProductCreated => GetString(nameof(ProductCreated));

    public static string ProductCatalogTitle => GetString(nameof(ProductCatalogTitle));

    public static string PointOfSaleTitle => GetString(nameof(PointOfSaleTitle));

    public static string PointOfSaleSearch => GetString(nameof(PointOfSaleSearch));

    public static string PointOfSaleEmpty => GetString(nameof(PointOfSaleEmpty));

    public static string PointOfSaleVariants => GetString(nameof(PointOfSaleVariants));

    public static string PointOfSaleSelectVariant => GetString(nameof(PointOfSaleSelectVariant));

    public static string PointOfSaleStock => GetString(nameof(PointOfSaleStock));

    public static string PosCartTitle => GetString(nameof(PosCartTitle));

    public static string PosCartAddSelected => GetString(nameof(PosCartAddSelected));

    public static string PosCartEmpty => GetString(nameof(PosCartEmpty));

    public static string PosCartQuantity => GetString(nameof(PosCartQuantity));

    public static string PosCartDecrease => GetString(nameof(PosCartDecrease));

    public static string PosCartIncrease => GetString(nameof(PosCartIncrease));

    public static string PosCartRemove => GetString(nameof(PosCartRemove));

    public static string PosCartLineDiscountPercent => GetString(nameof(PosCartLineDiscountPercent));

    public static string PosCartLineDiscountAmount => GetString(nameof(PosCartLineDiscountAmount));

    public static string PosCartGlobalDiscountPercent => GetString(nameof(PosCartGlobalDiscountPercent));

    public static string PosCartGlobalDiscountAmount => GetString(nameof(PosCartGlobalDiscountAmount));

    public static string PosCartSubtotal => GetString(nameof(PosCartSubtotal));

    public static string PosCartDiscountTotal => GetString(nameof(PosCartDiscountTotal));

    public static string PosCartTotal => GetString(nameof(PosCartTotal));

    public static string PosCartClear => GetString(nameof(PosCartClear));

    public static string PosCartStockLimit => GetString(nameof(PosCartStockLimit));

    public static string PosCartDiscountBasisPointsHelp => GetString(nameof(PosCartDiscountBasisPointsHelp));

    public static string PosCartMinimumQuantity => GetString(nameof(PosCartMinimumQuantity));

    public static string CashierSearchPlaceholder => GetString(nameof(CashierSearchPlaceholder));

    public static string CashierNoProducts => GetString(nameof(CashierNoProducts));

    public static string CashierWholesaleBadge => GetString(nameof(CashierWholesaleBadge));

    public static string CashierClosedBlocked => GetString(nameof(CashierClosedBlocked));

    public static string CashierOwnerDiscountAuthorization =>
        GetString(nameof(CashierOwnerDiscountAuthorization));

    public static string CashierDiscountButton => GetString(nameof(CashierDiscountButton));

    public static string CashierAuthorizeDiscount =>
        GetString(nameof(CashierAuthorizeDiscount));

    public static string CashierOwnerAuthorizationRequired =>
        GetString(nameof(CashierOwnerAuthorizationRequired));

    public static string CashierOwnerDiscountAuthorized =>
        GetString(nameof(CashierOwnerDiscountAuthorized));

    public static string CashierShortcutLegend =>
        GetString(nameof(CashierShortcutLegend));

    public static string CashierCloseStep => GetString(nameof(CashierCloseStep));

    public static string CashierPrevious => GetString(nameof(CashierPrevious));

    public static string CashierNext => GetString(nameof(CashierNext));

    public static string CashierStockAvailable =>
        GetString(nameof(CashierStockAvailable));

    public static string CashierStockLow => GetString(nameof(CashierStockLow));

    public static string CashierOutOfStock => GetString(nameof(CashierOutOfStock));

    public static string PaymentTitle => GetString(nameof(PaymentTitle));

    public static string PaymentTotal => GetString(nameof(PaymentTotal));

    public static string PaymentRemaining => GetString(nameof(PaymentRemaining));

    public static string PaymentMethod => GetString(nameof(PaymentMethod));

    public static string PaymentAllocated => GetString(nameof(PaymentAllocated));

    public static string PaymentTendered => GetString(nameof(PaymentTendered));

    public static string PaymentReference => GetString(nameof(PaymentReference));

    public static string PaymentChange => GetString(nameof(PaymentChange));

    public static string PaymentAdd => GetString(nameof(PaymentAdd));

    public static string PaymentRemove => GetString(nameof(PaymentRemove));

    public static string PaymentConfirm => GetString(nameof(PaymentConfirm));

    public static string InvoiceA4 => GetString(nameof(InvoiceA4));

    public static string InvoiceCustomerTitle => GetString(nameof(InvoiceCustomerTitle));

    public static string InvoiceCustomerName => GetString(nameof(InvoiceCustomerName));

    public static string InvoiceCustomerNif => GetString(nameof(InvoiceCustomerNif));

    public static string InvoiceCustomerAddress => GetString(nameof(InvoiceCustomerAddress));

    public static string InvoiceIssue => GetString(nameof(InvoiceIssue));

    public static string InvoiceRetry => GetString(nameof(InvoiceRetry));

    public static string InvoiceSaveDialogTitle => GetString(nameof(InvoiceSaveDialogTitle));

    public static string InvoicePdfFilter => GetString(nameof(InvoicePdfFilter));

    public static string InvoiceOutputFailed => GetString(nameof(InvoiceOutputFailed));

    public static string InvoiceGenerationFailed => GetString(nameof(InvoiceGenerationFailed));

    public static string InvoiceCreated => GetString(nameof(InvoiceCreated));

    public static string PaymentNoMethods => GetString(nameof(PaymentNoMethods));

    public static string Cancel => GetString(nameof(Cancel));

    public static string CashOpenTitle => GetString(nameof(CashOpenTitle));

    public static string CashOpenStatus => GetString(nameof(CashOpenStatus));

    public static string CashOpeningFloat => GetString(nameof(CashOpeningFloat));

    public static string CashOpen => GetString(nameof(CashOpen));

    public static string CashOpenSuccess => GetString(nameof(CashOpenSuccess));

    public static string CashSessionRequired => GetString(nameof(CashSessionRequired));

    public static string CashPreviousDaySessionRequired =>
        GetString(nameof(CashPreviousDaySessionRequired));

    public static string CashPreviousSessionWarning =>
        GetString(nameof(CashPreviousSessionWarning));

    public static string CashCloseNow => GetString(nameof(CashCloseNow));

    public static string CashCloseTitle => GetString(nameof(CashCloseTitle));

    public static string CashCountPrompt => GetString(nameof(CashCountPrompt));

    public static string CashCounted => GetString(nameof(CashCounted));

    public static string CashFloatLeft => GetString(nameof(CashFloatLeft));

    public static string CashVarianceReason => GetString(nameof(CashVarianceReason));

    public static string CashCloseCalculate => GetString(nameof(CashCloseCalculate));

    public static string CashCloseConfirm => GetString(nameof(CashCloseConfirm));

    public static string CashCloseExpected => GetString(nameof(CashCloseExpected));

    public static string CashCloseVariance => GetString(nameof(CashCloseVariance));

    public static string CashRemittanceAmount => GetString(nameof(CashRemittanceAmount));

    public static string CashRemittancePendingTitle =>
        GetString(nameof(CashRemittancePendingTitle));

    public static string CashRemittanceConfirm =>
        GetString(nameof(CashRemittanceConfirm));

    public static string CashRemittanceConfirmSuccess =>
        GetString(nameof(CashRemittanceConfirmSuccess));

    public static string CashSessionHistoryTitle =>
        GetString(nameof(CashSessionHistoryTitle));

    public static string CashSessionHistoryPage =>
        GetString(nameof(CashSessionHistoryPage));

    public static string CashSessionHistorySession =>
        GetString(nameof(CashSessionHistorySession));

    public static string CashSessionHistorySellerFilter =>
        GetString(nameof(CashSessionHistorySellerFilter));

    public static string CashSessionHistoryEmpty =>
        GetString(nameof(CashSessionHistoryEmpty));

    public static string CashSessionHistorySearch =>
        GetString(nameof(CashSessionHistorySearch));

    public static string CashSessionHistoryClearFilters =>
        GetString(nameof(CashSessionHistoryClearFilters));

    public static string CashSessionHistoryPrevious =>
        GetString(nameof(CashSessionHistoryPrevious));

    public static string CashSessionHistoryNext =>
        GetString(nameof(CashSessionHistoryNext));

    public static string CashSessionHistoryState =>
        GetString(nameof(CashSessionHistoryState));

    public static string CashSessionHistoryOpen =>
        GetString(nameof(CashSessionHistoryOpen));

    public static string CashSessionHistoryClosed =>
        GetString(nameof(CashSessionHistoryClosed));

    public static string CashSessionHistoryOpeningFloat =>
        GetString(nameof(CashSessionHistoryOpeningFloat));

    public static string CashSessionHistoryExpected =>
        GetString(nameof(CashSessionHistoryExpected));

    public static string CashSessionHistoryCounted =>
        GetString(nameof(CashSessionHistoryCounted));

    public static string CashSessionHistoryVariance =>
        GetString(nameof(CashSessionHistoryVariance));

    public static string CashSessionHistoryReason =>
        GetString(nameof(CashSessionHistoryReason));

    public static string CashSessionHistoryFloatLeft =>
        GetString(nameof(CashSessionHistoryFloatLeft));

    public static string CashSessionHistoryRemittance =>
        GetString(nameof(CashSessionHistoryRemittance));

    public static string CashSessionHistoryRemittanceState =>
        GetString(nameof(CashSessionHistoryRemittanceState));

    public static string CashSessionHistoryNoRemittance =>
        GetString(nameof(CashSessionHistoryNoRemittance));

    public static string CashSessionHistoryRemittancePending =>
        GetString(nameof(CashSessionHistoryRemittancePending));

    public static string CashSessionHistoryRemittanceConfirmed =>
        GetString(nameof(CashSessionHistoryRemittanceConfirmed));

    public static string CashSessionHistoryConfirmedBy =>
        GetString(nameof(CashSessionHistoryConfirmedBy));

    public static string CashSessionHistoryReceivedAt =>
        GetString(nameof(CashSessionHistoryReceivedAt));

    public static string CashCloseSuccess => GetString(nameof(CashCloseSuccess));

    public static string CashMovementTitle => GetString(nameof(CashMovementTitle));

    public static string CashMovementAmount => GetString(nameof(CashMovementAmount));

    public static string CashMovementReason => GetString(nameof(CashMovementReason));

    public static string CashMovementExpense => GetString(nameof(CashMovementExpense));

    public static string CashMovementWithdrawal => GetString(nameof(CashMovementWithdrawal));

    public static string CashMovementDeposit => GetString(nameof(CashMovementDeposit));

    public static string CashMovementSuccess => GetString(nameof(CashMovementSuccess));

    public static string CashBanknoteCount => GetString(nameof(CashBanknoteCount));

    public static string CashDenominationTotal => GetString(nameof(CashDenominationTotal));

    public static string CashDenominationInvalid => GetString(nameof(CashDenominationInvalid));

    public static string CashRemittanceSlipTitle => GetString(nameof(CashRemittanceSlipTitle));

    public static string CashSlipDate => GetString(nameof(CashSlipDate));

    public static string CashSlipSession => GetString(nameof(CashSlipSession));

    public static string CashSlipSeller => GetString(nameof(CashSlipSeller));

    public static string CashSlipOpeningFloat => GetString(nameof(CashSlipOpeningFloat));

    public static string CashSlipExpected => GetString(nameof(CashSlipExpected));

    public static string CashSlipCounted => GetString(nameof(CashSlipCounted));

    public static string CashSlipVariance => GetString(nameof(CashSlipVariance));

    public static string CashSlipVarianceReason => GetString(nameof(CashSlipVarianceReason));

    public static string CashSlipFloatLeft => GetString(nameof(CashSlipFloatLeft));

    public static string CashSlipRemittance => GetString(nameof(CashSlipRemittance));

    public static string CashSlipTickets => GetString(nameof(CashSlipTickets));

    public static string CashSlipNoTickets => GetString(nameof(CashSlipNoTickets));

    public static string CashSlipSellerSignature => GetString(nameof(CashSlipSellerSignature));

    public static string CashSlipOwnerSignature => GetString(nameof(CashSlipOwnerSignature));

    public static string CashSlipSignatureLine => GetString(nameof(CashSlipSignatureLine));

    public static string CashRemittancePrint => GetString(nameof(CashRemittancePrint));

    public static string CashDailySummaryTitle => GetString(nameof(CashDailySummaryTitle));

    public static string CashDailySummaryPrint => GetString(nameof(CashDailySummaryPrint));

    public static string CashReportPrintFailed => GetString(nameof(CashReportPrintFailed));

    public static string CashReportPrintSuccess => GetString(nameof(CashReportPrintSuccess));

    public static string ReportDashboardTitle => GetString(nameof(ReportDashboardTitle));

    public static string ReportPeriod => GetString(nameof(ReportPeriod));

    public static string ReportPeriodDay => GetString(nameof(ReportPeriodDay));

    public static string ReportPeriodWeek => GetString(nameof(ReportPeriodWeek));

    public static string ReportPeriodMonth => GetString(nameof(ReportPeriodMonth));

    public static string ReportPeriodYear => GetString(nameof(ReportPeriodYear));

    public static string ReportPeriodCustom => GetString(nameof(ReportPeriodCustom));

    public static string ReportReferenceDate => GetString(nameof(ReportReferenceDate));

    public static string ReportFromDate => GetString(nameof(ReportFromDate));

    public static string ReportToDate => GetString(nameof(ReportToDate));

    public static string ReportRefresh => GetString(nameof(ReportRefresh));

    public static string ReportExportCsv => GetString(nameof(ReportExportCsv));

    public static string ReportCsvSaveDialogTitle => GetString(nameof(ReportCsvSaveDialogTitle));

    public static string ReportCsvFileFilter => GetString(nameof(ReportCsvFileFilter));

    public static string ReportCsvOutputFailed => GetString(nameof(ReportCsvOutputFailed));

    public static string ReportCsvMetric => GetString(nameof(ReportCsvMetric));

    public static string ReportCsvValue => GetString(nameof(ReportCsvValue));

    public static string ReportCsvRevenue => GetString(nameof(ReportCsvRevenue));

    public static string ReportCsvAmount => GetString(nameof(ReportCsvAmount));

    public static string ReportCsvGrossMargin => GetString(nameof(ReportCsvGrossMargin));

    public static string ReportRevenue => GetString(nameof(ReportRevenue));

    public static string ReportPreviousRevenue => GetString(nameof(ReportPreviousRevenue));

    public static string ReportRevenueChange => GetString(nameof(ReportRevenueChange));

    public static string ReportRevenueChangePercent => GetString(nameof(ReportRevenueChangePercent));

    public static string ReportAverageBasket => GetString(nameof(ReportAverageBasket));

    public static string ReportNoSales => GetString(nameof(ReportNoSales));

    public static string ReportNotComparable => GetString(nameof(ReportNotComparable));

    public static string ReportInvalidReferenceDate => GetString(nameof(ReportInvalidReferenceDate));

    public static string ReportInvalidCustomPeriod => GetString(nameof(ReportInvalidCustomPeriod));

    public static string ReportTopProductsTitle => GetString(nameof(ReportTopProductsTitle));

    public static string ReportTopProductsSort => GetString(nameof(ReportTopProductsSort));

    public static string ReportTopProductsByQuantity => GetString(nameof(ReportTopProductsByQuantity));

    public static string ReportTopProductsByRevenue => GetString(nameof(ReportTopProductsByRevenue));

    public static string ReportTopProductsByVariant => GetString(nameof(ReportTopProductsByVariant));

    public static string ReportAllCategories => GetString(nameof(ReportAllCategories));

    public static string ReportAllGenders => GetString(nameof(ReportAllGenders));

    public static string ReportTopProductsName => GetString(nameof(ReportTopProductsName));

    public static string ReportTopProductsRank => GetString(nameof(ReportTopProductsRank));

    public static string ReportTopProductsCategory => GetString(nameof(ReportTopProductsCategory));

    public static string ReportTopProductsGender => GetString(nameof(ReportTopProductsGender));

    public static string ReportTopProductsVariant => GetString(nameof(ReportTopProductsVariant));

    public static string ReportTopProductsQuantity => GetString(nameof(ReportTopProductsQuantity));

    public static string ReportTopProductsRevenue => GetString(nameof(ReportTopProductsRevenue));

    public static string ReportTopProductsEmpty => GetString(nameof(ReportTopProductsEmpty));

    public static string ReportsPageTitle => GetString(nameof(ReportsPageTitle));

    public static string ReportTabCategories => GetString(nameof(ReportTabCategories));

    public static string ReportTabSellers => GetString(nameof(ReportTabSellers));

    public static string ReportTabPaymentMethods => GetString(nameof(ReportTabPaymentMethods));

    public static string ReportTabMarginAndDeadStock => GetString(nameof(ReportTabMarginAndDeadStock));

    public static string ReportCategoryChartTitle => GetString(nameof(ReportCategoryChartTitle));

    public static string ReportSellerChartTitle => GetString(nameof(ReportSellerChartTitle));

    public static string ReportPaymentMethodChartTitle => GetString(nameof(ReportPaymentMethodChartTitle));

    public static string ReportSalesCount => GetString(nameof(ReportSalesCount));

    public static string ReportPaymentCount => GetString(nameof(ReportPaymentCount));

    public static string ReportQuantity => GetString(nameof(ReportQuantity));

    public static string ReportAmount => GetString(nameof(ReportAmount));

    public static string ReportNoCategorySales => GetString(nameof(ReportNoCategorySales));

    public static string ReportNoSellerSales => GetString(nameof(ReportNoSellerSales));

    public static string ReportNoPaymentSales => GetString(nameof(ReportNoPaymentSales));

    public static string ReportGrossMargin => GetString(nameof(ReportGrossMargin));

    public static string ReportCostedLines => GetString(nameof(ReportCostedLines));

    public static string ReportCostedQuantity => GetString(nameof(ReportCostedQuantity));

    public static string ReportUncostedLines => GetString(nameof(ReportUncostedLines));

    public static string ReportUncostedQuantity => GetString(nameof(ReportUncostedQuantity));

    public static string ReportDeadStockDays => GetString(nameof(ReportDeadStockDays));

    public static string ReportDeadStockTitle => GetString(nameof(ReportDeadStockTitle));

    public static string ReportDeadStockEmpty => GetString(nameof(ReportDeadStockEmpty));

    public static string ReportNeverSold => GetString(nameof(ReportNeverSold));

    public static string ReportDeadStockLastSale => GetString(nameof(ReportDeadStockLastSale));

    public static string ReportDaysWithoutSale => GetString(nameof(ReportDaysWithoutSale));

    public static string ReportDeadStockProduct => GetString(nameof(ReportDeadStockProduct));

    public static string ReportDeadStockVariant => GetString(nameof(ReportDeadStockVariant));

    public static string ReportStockOnHand => GetString(nameof(ReportStockOnHand));

    public static string ReportInvalidDeadStockDays => GetString(nameof(ReportInvalidDeadStockDays));

    public static string CashJournalTitle => GetString(nameof(CashJournalTitle));

    public static string CashJournalNoSession => GetString(nameof(CashJournalNoSession));

    public static string CashJournalCompletedCount => GetString(nameof(CashJournalCompletedCount));

    public static string CashJournalCancelledCount => GetString(nameof(CashJournalCancelledCount));

    public static string CashJournalSalesTotal => GetString(nameof(CashJournalSalesTotal));

    public static string CashJournalOpeningFloat => GetString(nameof(CashJournalOpeningFloat));

    public static string CashJournalCashSales => GetString(nameof(CashJournalCashSales));

    public static string CashJournalCancelledCash => GetString(nameof(CashJournalCancelledCash));

    public static string CashJournalOtherPayments => GetString(nameof(CashJournalOtherPayments));

    public static string CashJournalMovements => GetString(nameof(CashJournalMovements));

    public static string CashJournalExpected => GetString(nameof(CashJournalExpected));

    public static string CashJournalTicket => GetString(nameof(CashJournalTicket));

    public static string CashJournalDate => GetString(nameof(CashJournalDate));

    public static string CashJournalSaleTotal => GetString(nameof(CashJournalSaleTotal));

    public static string CashJournalCashRetained => GetString(nameof(CashJournalCashRetained));

    public static string CashJournalCashCumulative => GetString(nameof(CashJournalCashCumulative));

    public static string CashJournalStatusCompleted => GetString(nameof(CashJournalStatusCompleted));

    public static string CashJournalStatusCancelled => GetString(nameof(CashJournalStatusCancelled));

    public static string CheckoutStart => GetString(nameof(CheckoutStart));

    public static string HoldCart => GetString(nameof(HoldCart));

    public static string ResumeCart => GetString(nameof(ResumeCart));

    public static string HeldCartsTitle => GetString(nameof(HeldCartsTitle));

    public static string HeldCartLabel => GetString(nameof(HeldCartLabel));

    public static string HistoryTitle => GetString(nameof(HistoryTitle));

    public static string SalesHistoryPage => GetString(nameof(SalesHistoryPage));

    public static string SaleDetailLinesTitle => GetString(nameof(SaleDetailLinesTitle));

    public static string SaleLineUnitPrice => GetString(nameof(SaleLineUnitPrice));

    public static string SaleDetailPaymentsTitle => GetString(nameof(SaleDetailPaymentsTitle));

    public static string HistoryTicketFilter => GetString(nameof(HistoryTicketFilter));

    public static string HistoryFromDate => GetString(nameof(HistoryFromDate));

    public static string HistoryToDate => GetString(nameof(HistoryToDate));

    public static string HistorySeller => GetString(nameof(HistorySeller));

    public static string HistoryRefresh => GetString(nameof(HistoryRefresh));

    public static string HistoryDetail => GetString(nameof(HistoryDetail));

    public static string HistoryIssueInvoice => GetString(nameof(HistoryIssueInvoice));

    public static string HistoryCancelSale => GetString(nameof(HistoryCancelSale));

    public static string CancellationReason => GetString(nameof(CancellationReason));

    public static string RefundMethod => GetString(nameof(RefundMethod));

    public static string HistoryStatus => GetString(nameof(HistoryStatus));

    public static string TicketNumber => GetString(nameof(TicketNumber));

    public static string HistoryDate => GetString(nameof(HistoryDate));

    public static string HistorySellerName => GetString(nameof(HistorySellerName));

    public static string HistoryTotal => GetString(nameof(HistoryTotal));

    public static string HistoryEmpty => GetString(nameof(HistoryEmpty));

    public static string SaleCompleted => GetString(nameof(SaleCompleted));

    public static string ReprintCurrentTicket => GetString(nameof(ReprintCurrentTicket));

    public static string ReceiptPrintFailed => GetString(nameof(ReceiptPrintFailed));

    public static string PrinterNotConfiguredMessage => GetString(nameof(PrinterNotConfiguredMessage));

    public static string ReceiptPreviewTitle => GetString(nameof(ReceiptPreviewTitle));

    public static string ReceiptTelephone => GetString(nameof(ReceiptTelephone));

    public static string ReceiptNif => GetString(nameof(ReceiptNif));

    public static string ReceiptStat => GetString(nameof(ReceiptStat));

    public static string ReceiptTicket => GetString(nameof(ReceiptTicket));

    public static string ReceiptSeller => GetString(nameof(ReceiptSeller));

    public static string ReceiptSubtotal => GetString(nameof(ReceiptSubtotal));

    public static string ReceiptDiscount => GetString(nameof(ReceiptDiscount));

    public static string ReceiptTotal => GetString(nameof(ReceiptTotal));

    public static string ReceiptChange => GetString(nameof(ReceiptChange));

    public static string ReceiptReference => GetString(nameof(ReceiptReference));

    public static string SaleCancelled => GetString(nameof(SaleCancelled));

    public static string ConfirmSaleCancellation => GetString(nameof(ConfirmSaleCancellation));

    public static string HistoryClear => GetString(nameof(HistoryClear));

    public static string HeldCartEmpty => GetString(nameof(HeldCartEmpty));

    public static string CatalogSearch => GetString(nameof(CatalogSearch));

    public static string CatalogCategoryFilter => GetString(nameof(CatalogCategoryFilter));

    public static string CatalogColorFilter => GetString(nameof(CatalogColorFilter));

    public static string CatalogSizeFilter => GetString(nameof(CatalogSizeFilter));

    public static string CatalogGenderFilter => GetString(nameof(CatalogGenderFilter));

    public static string CatalogLowStockOnly => GetString(nameof(CatalogLowStockOnly));

    public static string CatalogClearFilters => GetString(nameof(CatalogClearFilters));

    public static string CatalogStock => GetString(nameof(CatalogStock));

    public static string CatalogRetailPriceColumn => GetString(nameof(CatalogRetailPriceColumn));

    public static string CatalogWholesalePriceColumn => GetString(nameof(CatalogWholesalePriceColumn));

    public static string CatalogVariants => GetString(nameof(CatalogVariants));

    public static string CatalogPageStatus => GetString(nameof(CatalogPageStatus));

    public static string CatalogPreviousPage => GetString(nameof(CatalogPreviousPage));

    public static string CatalogNextPage => GetString(nameof(CatalogNextPage));

    public static string CatalogEmpty => GetString(nameof(CatalogEmpty));

    public static string CatalogProductVariantsTitle => GetString(nameof(CatalogProductVariantsTitle));

    public static string CatalogVariantIdentity => GetString(nameof(CatalogVariantIdentity));

    public static string CatalogVariantSku => GetString(nameof(CatalogVariantSku));

    public static string CatalogVariantBarcode => GetString(nameof(CatalogVariantBarcode));

    public static string CatalogVariantStock => GetString(nameof(CatalogVariantStock));

    public static string CatalogConfirmDeactivation => GetString(nameof(CatalogConfirmDeactivation));

    public static string CatalogDeactivateProduct => GetString(nameof(CatalogDeactivateProduct));

    public static string CatalogDeactivateVariant => GetString(nameof(CatalogDeactivateVariant));

    public static string CatalogProductDeactivated => GetString(nameof(CatalogProductDeactivated));

    public static string CatalogVariantDeactivated => GetString(nameof(CatalogVariantDeactivated));

    public static string InventoryTitle => GetString(nameof(InventoryTitle));

    public static string InventoryLowStockOnly => GetString(nameof(InventoryLowStockOnly));

    public static string InventoryVariant => GetString(nameof(InventoryVariant));

    public static string InventoryColor => GetString(nameof(InventoryColor));

    public static string InventorySize => GetString(nameof(InventorySize));

    public static string InventoryQuantity => GetString(nameof(InventoryQuantity));

    public static string InventoryReorderLevel => GetString(nameof(InventoryReorderLevel));

    public static string InventoryReceiveTitle => GetString(nameof(InventoryReceiveTitle));

    public static string InventoryAdjustmentTitle => GetString(nameof(InventoryAdjustmentTitle));

    public static string InventoryMovementQuantity => GetString(nameof(InventoryMovementQuantity));

    public static string InventoryUnitCost => GetString(nameof(InventoryUnitCost));

    public static string InventoryReason => GetString(nameof(InventoryReason));

    public static string InventoryReceive => GetString(nameof(InventoryReceive));

    public static string InventoryAdjust => GetString(nameof(InventoryAdjust));

    public static string InventoryHistory => GetString(nameof(InventoryHistory));

    public static string InventoryMovementDate => GetString(nameof(InventoryMovementDate));

    public static string InventoryMovementType => GetString(nameof(InventoryMovementType));

    public static string InventoryMovementDelta => GetString(nameof(InventoryMovementDelta));

    public static string InventoryMovementUser => GetString(nameof(InventoryMovementUser));

    public static string InventoryMovementUnitCost => GetString(nameof(InventoryMovementUnitCost));

    public static string InventoryMovementReason => GetString(nameof(InventoryMovementReason));

    public static string InventoryPageStatus => GetString(nameof(InventoryPageStatus));

    public static string InventoryPreviousPage => GetString(nameof(InventoryPreviousPage));

    public static string InventoryNextPage => GetString(nameof(InventoryNextPage));

    public static string InventoryMovementSaved => GetString(nameof(InventoryMovementSaved));

    public static string InventoryTypeInitial => GetString(nameof(InventoryTypeInitial));

    public static string InventoryTypeReceipt => GetString(nameof(InventoryTypeReceipt));

    public static string InventoryTypeSale => GetString(nameof(InventoryTypeSale));

    public static string InventoryTypeSaleCancellation => GetString(nameof(InventoryTypeSaleCancellation));

    public static string InventoryTypeAdjustment => GetString(nameof(InventoryTypeAdjustment));

    public static string InventoryTypeReturn => GetString(nameof(InventoryTypeReturn));

    public static string PrinterSettingsTitle => GetString(nameof(PrinterSettingsTitle));

    public static string PrinterSettingsName => GetString(nameof(PrinterSettingsName));

    public static string PrinterSettingsColumns => GetString(nameof(PrinterSettingsColumns));

    public static string PrinterSettingsCodePage => GetString(nameof(PrinterSettingsCodePage));

    public static string PrinterSettingsEncoding => GetString(nameof(PrinterSettingsEncoding));

    public static string PrinterSettingsSave => GetString(nameof(PrinterSettingsSave));

    public static string PrinterSettingsSaved => GetString(nameof(PrinterSettingsSaved));

    public static string BackupTitle => GetString(nameof(BackupTitle));

    public static string BackupDescription => GetString(nameof(BackupDescription));

    public static string BackupCreateManual => GetString(nameof(BackupCreateManual));

    public static string BackupCreated => GetString(nameof(BackupCreated));

    public static string BackupUsbCopiesCreated => GetString(nameof(BackupUsbCopiesCreated));

    public static string BackupNoUsbDetected => GetString(nameof(BackupNoUsbDetected));

    public static string BackupUsbCopyFailures => GetString(nameof(BackupUsbCopyFailures));

    public static string BackupRetentionWarning => GetString(nameof(BackupRetentionWarning));

    public static string BackupAutomaticFailure => GetString(nameof(BackupAutomaticFailure));

    public static string BackupAutomaticWarning => GetString(nameof(BackupAutomaticWarning));

    public static string ResetApplicationTitle => GetString(nameof(ResetApplicationTitle));

    public static string ResetApplicationDescription => GetString(nameof(ResetApplicationDescription));

    public static string ResetApplicationAction => GetString(nameof(ResetApplicationAction));

    public static string ResetApplicationWarning => GetString(nameof(ResetApplicationWarning));

    public static string ResetApplicationPasswordPrompt => GetString(nameof(ResetApplicationPasswordPrompt));

    public static string ResetApplicationConfirm => GetString(nameof(ResetApplicationConfirm));

    public static string ResetApplicationSuccess => GetString(nameof(ResetApplicationSuccess));

    public static string ResetApplicationImageWarning => GetString(nameof(ResetApplicationImageWarning));

    public static string ResetApplicationRestartFailed => GetString(nameof(ResetApplicationRestartFailed));

    public static string ShopLogoTitle => GetString(nameof(ShopLogoTitle));

    public static string ShopLogoChoose => GetString(nameof(ShopLogoChoose));

    public static string ShopLogoRemove => GetString(nameof(ShopLogoRemove));

    public static string ShopLogoConfigured => GetString(nameof(ShopLogoConfigured));

    public static string ShopLogoMissing => GetString(nameof(ShopLogoMissing));

    public static string ShopLogoSaved => GetString(nameof(ShopLogoSaved));

    public static string ShopLogoRemoved => GetString(nameof(ShopLogoRemoved));

    public static string ShopLogoFileFilter => GetString(nameof(ShopLogoFileFilter));

    public static string ShopLogoDialogTitle => GetString(nameof(ShopLogoDialogTitle));

    public static string ShopLogoTooLarge => GetString(nameof(ShopLogoTooLarge));

    public static string ShopLogoReadFailed => GetString(nameof(ShopLogoReadFailed));

    public static string PrinterTestTitle => GetString(nameof(PrinterTestTitle));

    public static string PrinterTestAccents => GetString(nameof(PrinterTestAccents));

    public static string PrinterTestBarcode => GetString(nameof(PrinterTestBarcode));

    public static string PrinterSettingsTest => GetString(nameof(PrinterSettingsTest));

    public static string PrinterTestSent => GetString(nameof(PrinterTestSent));

    public static string AuditUserFilter => GetString(nameof(AuditUserFilter));

    public static string AuditActionFilter => GetString(nameof(AuditActionFilter));

    public static string AuditEmpty => GetString(nameof(AuditEmpty));

    public static string AuditDate => GetString(nameof(AuditDate));

    public static string AuditUser => GetString(nameof(AuditUser));

    public static string AuditAction => GetString(nameof(AuditAction));

    public static string AuditEntity => GetString(nameof(AuditEntity));

    public static string AuditEntityId => GetString(nameof(AuditEntityId));

    public static string AuditDetails => GetString(nameof(AuditDetails));

    public static string AuditPage => GetString(nameof(AuditPage));

    public static string ShopProfileTitle => GetString(nameof(ShopProfileTitle));

    public static string ShopProfileTicketFooter => GetString(nameof(ShopProfileTicketFooter));

    public static string ShopProfileMaxDiscount => GetString(nameof(ShopProfileMaxDiscount));

    public static string ShopProfileMaxDiscountHint => GetString(nameof(ShopProfileMaxDiscountHint));

    public static string ShopProfileAllowNegativeStock => GetString(nameof(ShopProfileAllowNegativeStock));

    public static string ShopProfileLowStockDefault => GetString(nameof(ShopProfileLowStockDefault));

    public static string ShopProfileSave => GetString(nameof(ShopProfileSave));

    public static string ShopProfileSaved => GetString(nameof(ShopProfileSaved));

    public static string InventoryValuation => GetString(nameof(InventoryValuation));

    public static string BackupRestored => GetString(nameof(BackupRestored));

    public static string BackupRestoreUnavailable => GetString(nameof(BackupRestoreUnavailable));

    public static string BackupRestoreAction => GetString(nameof(BackupRestoreAction));

    public static string BackupRestoreDescription => GetString(nameof(BackupRestoreDescription));

    public static string BackupRestoreDialogTitle => GetString(nameof(BackupRestoreDialogTitle));

    public static string BackupRestoreFileFilter => GetString(nameof(BackupRestoreFileFilter));

    public static string BackupRestoreConfirm => GetString(nameof(BackupRestoreConfirm));

    public static string BackupRestoreFailedTitle => GetString(nameof(BackupRestoreFailedTitle));

    private static string GetString(string name) =>
        ResourceManager.GetString(name, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing UI resource: {name}");
}
