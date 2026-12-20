import { Document, Fixed, Image as FormeImage, Page, StyleSheet, Text as FormeText, View } from '@formepdf/react';
import type { FontRegistration } from '@formepdf/react';

import { Badge } from '@/components/pdf/badge/badge';
import { PdfCard } from '@/components/pdf/card/card';
import { Heading } from '@/components/pdf/heading/heading';
import { KeepTogether } from '@/components/pdf/keep-together/keep-together';
import { KeyValue } from '@/components/pdf/key-value/key-value';
import { PageBreak } from '@/components/pdf/page-break/page-break';
import { PageHeader } from '@/components/pdf/page-header/page-header';
import { PageNumber } from '@/components/pdf/page-number/page-number';
import { PdfQRCode } from '@/components/pdf/qrcode/qrcode';
import { Section } from '@/components/pdf/section/section';
import { PdfSignatureBlock } from '@/components/pdf/signature/signature';
import { Stack } from '@/components/pdf/stack/stack';
import { Table, TableBody, TableCell, TableFooter, TableHeader, TableRow } from '@/components/pdf/table/table';
import { Text } from '@/components/pdf/text/text';
import { PdfcnThemeProvider, usePdfcnTheme } from '@/components/pdf/theme-provider';
import { PdfWatermark } from '@/components/pdf/watermark/watermark';
import { amountInWords, formatDate, formatINR, quotationTotals, totalCft, utilizationPct } from '@/lib';
import { getPdfTheme, PDF_FONT_FAMILY } from '@/lib/pdf-engine';
import type { BankDetails, Client, CompanyDetails, Employee, PdfSettings, Quotation, VehicleType } from '@/types';

export interface QuotationPdfDocumentProps {
  quotation: Quotation;
  company: CompanyDetails;
  bank: BankDetails;
  client?: Client;
  supervisor?: Employee;
  vehicles: VehicleType[];
  settings: PdfSettings;
  fonts: FontRegistration[];
}

function buildUpiUri(bank: BankDetails, company: CompanyDetails, amount: number, refNo: string): string {
  const params = new URLSearchParams({
    pa: bank.upi,
    pn: company.name,
    cu: 'INR',
    tn: `Quotation ${refNo}`,
  });
  if (amount > 0) {
    params.set('am', String(Math.round(amount)));
  }
  return `upi://pay?${params.toString()}`;
}

function statusBadgeVariant(status: Quotation['status']): 'success' | 'warning' | 'destructive' | 'default' {
  if (status === 'Confirmed') return 'success';
  if (status === 'Pending') return 'warning';
  if (status === 'Cancelled' || status === 'Lost') return 'destructive';
  return 'default';
}

function formatRoute(fromCity: string, toCity: string): string {
  if (fromCity && toCity) return `${fromCity} to ${toCity}`;
  return fromCity || toCity || '—';
}

function QuotationPdfContent({
  quotation: q,
  company: co,
  bank,
  client,
  supervisor,
  vehicles,
  settings,
  fonts,
}: QuotationPdfDocumentProps) {
  const theme = usePdfcnTheme();
  const totals = quotationTotals(q);
  const linesCft = totalCft(q.lines);
  const cft = q.manualCft > 0 ? q.manualCft : linesCft;
  const chosenVehicle = vehicles.find((v) => v.name === q.vehicleName);
  const utilPct = chosenVehicle && cft > 0 ? utilizationPct(cft, chosenVehicle.capacityCft) : 0;

  const showBreakupTable = settings.showBreakup && q.pricingMode === 'breakup' && q.breakup.length > 0;
  const hasCftPage =
    (settings.template === 'detailed' || settings.showCftTable) && (q.lines.length > 0 || cft > 0);

  const clientDisplayName = client
    ? client.type === 'B2B'
      ? client.businessName || client.name
      : client.name
    : 'Valued Customer';

  const upiAmount = q.advance > 0 ? q.advance : totals.gross;
  const upiUri = bank.upi ? buildUpiUri(bank, co, upiAmount, q.number || 'QUO') : '';

  const styles = StyleSheet.create({
    page: {
      fontFamily: PDF_FONT_FAMILY,
      fontSize: 9,
      color: theme.colors.foreground,
      backgroundColor: theme.colors.background,
    },
    metaGrid: {
      flexDirection: 'row',
      gap: 10,
      marginTop: 6,
      marginBottom: 7,
    },
    metaCol: {
      flex: 1,
    },
    brandedBanner: {
      backgroundColor: theme.colors.primary,
      borderRadius: 4,
      paddingHorizontal: 14,
      paddingVertical: 10,
      marginBottom: 5,
      flexDirection: 'row',
      alignItems: 'center',
      justifyContent: 'space-between',
      gap: 12,
    },
    logoFrame: {
      width: 56,
      height: 36,
      backgroundColor: '#ffffff',
      borderRadius: 4,
      padding: 3,
      alignItems: 'center',
      justifyContent: 'center',
      flexShrink: 0,
    },
    logoImg: {
      width: 50,
      height: 30,
      objectFit: 'contain',
    },
    bannerTitle: {
      color: theme.colors.primaryForeground,
      fontSize: 14.5,
      fontWeight: 700,
    },
    bannerSubtitle: {
      color: theme.colors.primaryForeground,
      fontSize: 7.5,
      opacity: 0.9,
      marginTop: 2,
    },
    bannerRightLabel: {
      color: theme.colors.primaryForeground,
      fontSize: 10,
      fontWeight: 700,
      letterSpacing: 1,
      textAlign: 'right',
    },
    bannerRightSub: {
      color: theme.colors.primaryForeground,
      fontSize: 7.5,
      opacity: 0.9,
      marginTop: 2,
      textAlign: 'right',
    },
    sectionLabel: {
      fontSize: 7.5,
      fontWeight: 700,
      color: theme.colors.mutedForeground,
      letterSpacing: 0.6,
      textTransform: 'uppercase',
      marginBottom: 4,
    },
    companyStrip: {
      flexDirection: 'row',
      justifyContent: 'space-between',
      alignItems: 'center',
      paddingBottom: 5,
      marginBottom: 6,
      borderBottomWidth: 1,
      borderBottomColor: theme.colors.border,
      borderBottomStyle: 'solid',
    },
    companyMetaText: {
      fontSize: 7.5,
      color: theme.colors.mutedForeground,
      lineHeight: 1.35,
    },
    badgeRow: {
      flexDirection: 'row',
      alignItems: 'center',
      gap: 6,
      marginBottom: 4,
    },
    introText: {
      fontSize: 8,
      color: theme.colors.mutedForeground,
      lineHeight: 1.35,
      marginTop: 2,
      marginBottom: 6,
    },
    routeGrid: {
      flexDirection: 'row',
      gap: 12,
    },
    routeCell: {
      flex: 1,
    },
    routeValue: {
      fontSize: 8.5,
      color: theme.colors.foreground,
      fontWeight: 700,
      marginBottom: 2,
    },
    routeSub: {
      fontSize: 7.5,
      color: theme.colors.mutedForeground,
      lineHeight: 1.35,
    },
    totalsWrap: {
      flexDirection: 'row',
      justifyContent: 'flex-end',
      marginTop: 5,
    },
    totalsBox: {
      width: 245,
      backgroundColor: theme.colors.muted,
      borderWidth: 1,
      borderColor: theme.colors.border,
      borderStyle: 'solid',
      borderRadius: 4,
      padding: 8,
    },
    totalRow: {
      flexDirection: 'row',
      justifyContent: 'space-between',
      paddingVertical: 2,
    },
    totalLabel: {
      fontSize: 8.5,
      color: theme.colors.mutedForeground,
    },
    totalValue: {
      fontSize: 8.5,
      color: theme.colors.foreground,
      fontWeight: 500,
    },
    grandRow: {
      flexDirection: 'row',
      justifyContent: 'space-between',
      borderTopWidth: 1,
      borderTopColor: theme.colors.primary,
      borderTopStyle: 'solid',
      marginTop: 4,
      paddingTop: 5,
      paddingBottom: 2,
    },
    grandLabel: {
      fontSize: 10,
      fontWeight: 700,
      color: theme.colors.primary,
    },
    grandValue: {
      fontSize: 10.5,
      fontWeight: 700,
      color: theme.colors.primary,
    },
    balanceRow: {
      flexDirection: 'row',
      justifyContent: 'space-between',
      paddingTop: 2,
    },
    balanceLabel: {
      fontSize: 8,
      fontWeight: 700,
      color: theme.colors.foreground,
    },
    wordsBox: {
      marginTop: 5,
      paddingVertical: 4,
      paddingHorizontal: 8,
      borderLeftWidth: 3,
      borderLeftColor: theme.colors.primary,
      borderLeftStyle: 'solid',
      backgroundColor: theme.colors.muted,
    },
    wordsText: {
      fontSize: 8,
      color: theme.colors.foreground,
    },
    bottomRow: {
      flexDirection: 'row',
      gap: 10,
      marginTop: 5,
      alignItems: 'stretch',
    },
    bankBox: {
      flex: 1.4,
    },
    qrBox: {
      width: 90,
      alignItems: 'center',
      justifyContent: 'center',
      padding: 5,
      borderWidth: 1,
      borderColor: theme.colors.border,
      borderStyle: 'solid',
      borderRadius: 4,
      backgroundColor: '#ffffff',
    },
    termsSigRow: {
      flexDirection: 'row',
      gap: 14,
      marginTop: 6,
      paddingTop: 6,
      borderTopWidth: 1,
      borderTopColor: theme.colors.border,
      borderTopStyle: 'solid',
      alignItems: 'flex-end',
    },
    termsCol: {
      flex: 1,
    },
    sigCol: {
      width: 165,
    },
    termsText: {
      fontSize: 7.2,
      color: theme.colors.mutedForeground,
      lineHeight: 1.35,
    },
    footerBar: {
      flexDirection: 'row',
      justifyContent: 'space-between',
      alignItems: 'center',
      borderTopWidth: 0.75,
      borderTopColor: theme.colors.border,
      borderTopStyle: 'solid',
      paddingTop: 5,
      width: '100%',
    },
    utilBarTrack: {
      height: 8,
      width: '100%',
      backgroundColor: theme.colors.border,
      borderRadius: 4,
      marginTop: 6,
      overflow: 'hidden',
    },
    utilBarFill: {
      height: 8,
      width: `${Math.min(100, Math.max(2, utilPct))}%`,
      backgroundColor: utilPct > 100 ? theme.colors.destructive : theme.colors.primary,
      borderRadius: 4,
    },
    footerRow: {
      flexDirection: 'row',
      justifyContent: 'space-between',
      alignItems: 'center',
      width: '100%',
    },
    footerText: {
      fontSize: 7,
      color: theme.colors.mutedForeground,
    },
    pageTwoTitleRow: {
      flexDirection: 'row',
      justifyContent: 'space-between',
      alignItems: 'center',
      borderBottomWidth: 1.5,
      borderBottomColor: theme.colors.primary,
      borderBottomStyle: 'solid',
      paddingBottom: 6,
      marginBottom: 10,
    },
  });

  const subtitleParts = [co.tagline, co.website].filter(Boolean);
  const contactLine = [`${co.address}, ${co.city}, ${co.state} - ${co.pincode}`, co.phone, co.email]
    .filter(Boolean)
    .join('  |  ');
  const taxLine = [
    co.gstin ? `GSTIN: ${co.gstin}` : '',
    co.pan ? `PAN: ${co.pan}` : '',
  ]
    .filter(Boolean)
    .join('  |  ');

  const termsLines = q.terms
    .split('\n')
    .map((line) => line.trim())
    .filter(Boolean);

  return (
    <Document
      title={`Quotation ${q.number || ''}`}
      author={co.name}
      subject={`Quotation for Packing and Shifting Services - ${formatRoute(q.fromCity, q.toCity)}`}
      fonts={fonts}
      style={{ fontFamily: PDF_FONT_FAMILY }}
    >
      <Page
        size="A4"
        margin={{
          top: theme.spacing.page.marginTop,
          right: theme.spacing.page.marginRight,
          bottom: theme.spacing.page.marginBottom,
          left: theme.spacing.page.marginLeft,
        }}
        style={styles.page}
      >
        {settings.showWatermark && settings.watermarkText.trim() ? (
          <PdfWatermark
            text={settings.watermarkText.trim().toUpperCase()}
            opacity={0.07}
            fontSize={64}
            angle={-35}
            color={theme.colors.primary}
            fixed
          />
        ) : null}

        <Fixed position="footer">
          <View style={styles.footerBar}>
            <View style={{ flex: 3 }}>
              <FormeText style={styles.footerText}>
                {settings.footerText || `${co.name}  |  ${co.phone}`}
              </FormeText>
            </View>
            <View style={{ flex: 1 }}>
              <PageNumber format="Page {page} of {total}" size="xs" align="right" />
            </View>
          </View>
        </Fixed>

        {/* Branded Header with optional Company Logo */}
        {co.logoUrl ? (
          <View style={styles.brandedBanner}>
            <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10, flex: 1 }}>
              <View style={styles.logoFrame}>
                <FormeImage src={co.logoUrl} style={styles.logoImg} />
              </View>
              <View style={{ flex: 1 }}>
                <FormeText style={styles.bannerTitle}>{co.name}</FormeText>
                {subtitleParts.length > 0 ? (
                  <FormeText style={styles.bannerSubtitle}>{subtitleParts.join('  |  ')}</FormeText>
                ) : null}
              </View>
            </View>
            <View>
              <FormeText style={styles.bannerRightLabel}>QUOTATION</FormeText>
              <FormeText style={styles.bannerRightSub}>{`Ref: ${q.number || '—'}  |  ${formatDate(q.date)}`}</FormeText>
            </View>
          </View>
        ) : (
          <PageHeader
            variant="branded"
            title={co.name}
            subtitle={subtitleParts.join('  |  ')}
            rightText="QUOTATION"
            rightSubText={`Ref: ${q.number || '—'}  |  ${formatDate(q.date)}`}
            marginBottom={5}
            style={{ paddingTop: 10, paddingBottom: 10 }}
          />
        )}

        {/* Company Contact & Tax Strip */}
        <View style={styles.companyStrip}>
          <View style={{ flex: 1 }}>
            <FormeText style={styles.companyMetaText}>{contactLine}</FormeText>
            {taxLine ? <FormeText style={styles.companyMetaText}>{taxLine}</FormeText> : null}
          </View>
          <View style={{ marginLeft: 10 }}>
            <Badge label={q.status.toUpperCase()} variant={statusBadgeVariant(q.status)} size="sm" />
          </View>
        </View>

        {/* Title & Intro */}
        <Heading level={4} noMargin color="primary">
          Quotation for Packing and Shifting Services
        </Heading>
        <Text variant="xs" color="mutedForeground" noMargin style={styles.introText}>
          {settings.introText ||
            'Thank you for the opportunity to quote for your relocation requirement. Please find our quotation details below.'}
        </Text>

        {/* Addressee & Quotation Summary */}
        <View style={styles.metaGrid}>
          <View style={styles.metaCol}>
            <PdfCard variant="bordered" padding="sm">
              <FormeText style={styles.sectionLabel}>Addressed To</FormeText>
              <FormeText style={{ fontSize: 10, fontWeight: 700, color: theme.colors.foreground, marginBottom: 2 }}>
                {clientDisplayName}
              </FormeText>
              {client?.contactPerson ? (
                <FormeText style={styles.companyMetaText}>Attn: {client.contactPerson}</FormeText>
              ) : null}
              {client?.address || client?.city ? (
                <FormeText style={styles.companyMetaText}>
                  {[client.address, client.city].filter(Boolean).join(', ')}
                </FormeText>
              ) : null}
              {client?.phone || client?.email ? (
                <FormeText style={styles.companyMetaText}>
                  {[client.phone, client.email].filter(Boolean).join('  |  ')}
                </FormeText>
              ) : null}
              {client?.type === 'B2B' && (client.gstNumber || client.panNumber) ? (
                <FormeText style={{ ...styles.companyMetaText, marginTop: 2, fontWeight: 700 }}>
                  {[client.gstNumber ? `GST: ${client.gstNumber}` : '', client.panNumber ? `PAN: ${client.panNumber}` : '']
                    .filter(Boolean)
                    .join('  |  ')}
                </FormeText>
              ) : null}
            </PdfCard>
          </View>
          <View style={styles.metaCol}>
            <PdfCard variant="muted" padding="sm">
              <FormeText style={styles.sectionLabel}>Quotation Summary</FormeText>
              <KeyValue
                size="sm"
                labelFlex={0.75}
                boldValue
                items={[
                  { key: 'Ref Number', value: q.number || '—' },
                  { key: 'Quotation Date', value: formatDate(q.date) },
                  { key: 'Move Date', value: formatDate(q.movementDate) },
                  { key: 'Move Type', value: q.movementType },
                  { key: 'Payment Mode', value: q.paymentMode },
                  ...(supervisor
                    ? [{ key: 'Supervisor', value: `${supervisor.name} (${supervisor.phone})` }]
                    : []),
                ]}
              />
            </PdfCard>
          </View>
        </View>

        {/* Route & Vehicle Strip */}
        <PdfCard variant="bordered" padding="sm" style={{ marginBottom: 7 }}>
          <FormeText style={styles.sectionLabel}>Movement & Vehicle Details</FormeText>
          <View style={styles.routeGrid}>
            <View style={styles.routeCell}>
              <FormeText style={styles.routeValue}>From: {q.fromCity || '—'}</FormeText>
              <FormeText style={styles.routeSub}>{q.fromAddress || 'Address to be confirmed'}</FormeText>
              <FormeText style={styles.routeSub}>
                Floor {q.loadingFloor} ({q.loadingLift ? 'Lift available' : 'No lift'})
              </FormeText>
            </View>
            <View style={styles.routeCell}>
              <FormeText style={styles.routeValue}>To: {q.toCity || '—'}</FormeText>
              <FormeText style={styles.routeSub}>{q.toAddress || 'Address to be confirmed'}</FormeText>
              <FormeText style={styles.routeSub}>
                Floor {q.deliveryFloor} ({q.deliveryLift ? 'Lift available' : 'No lift'})
              </FormeText>
            </View>
            <View style={styles.routeCell}>
              <FormeText style={styles.routeValue}>{q.vehicleName || 'Vehicle TBD'}</FormeText>
              <FormeText style={styles.routeSub}>Cover: {q.coverType}</FormeText>
              <FormeText style={styles.routeSub}>
                {cft > 0
                  ? `Volume: ${cft.toFixed(1)} CFT${chosenVehicle ? ` (${utilPct}% util.)` : ''}`
                  : 'Volume: TBD'}
                {q.storageNeeded ? '  |  Storage incl.' : ''}
              </FormeText>
            </View>
          </View>
        </PdfCard>

        {/* Charges Table */}
        <FormeText style={styles.sectionLabel}>
          {showBreakupTable ? 'Charges Breakup' : 'Quotation Charges'}
        </FormeText>
        <Table variant="striped">
          <TableHeader>
            <TableRow>
              <TableCell header width="8%">#</TableCell>
              <TableCell header width="68%">Particulars / Description</TableCell>
              <TableCell header width="24%" align="right">Amount (INR)</TableCell>
            </TableRow>
          </TableHeader>
          <TableBody>
            {showBreakupTable ? (
              q.breakup.map((line, idx) => (
                <TableRow key={line.id}>
                  <TableCell width="8%">{String(idx + 1)}</TableCell>
                  <TableCell width="68%">{line.particular || 'Service charge'}</TableCell>
                  <TableCell width="24%" align="right">{formatINR(line.amount)}</TableCell>
                </TableRow>
              ))
            ) : (
              <TableRow>
                <TableCell width="8%">1</TableCell>
                <TableCell width="68%">
                  {`Door-to-door Packing, Loading, Transportation & Unloading (${formatRoute(q.fromCity, q.toCity)})`}
                </TableCell>
                <TableCell width="24%" align="right">{formatINR(totals.subTotal)}</TableCell>
              </TableRow>
            )}
            {totals.floorCharge > 0 ? (
              <TableRow>
                <TableCell width="8%">{String(showBreakupTable ? q.breakup.length + 1 : 2)}</TableCell>
                <TableCell width="68%">
                  {`Floor handling charges (${totals.floorCount} floor${totals.floorCount === 1 ? '' : 's'} without lift x ${formatINR(q.perFloorRate)})`}
                </TableCell>
                <TableCell width="24%" align="right">{formatINR(totals.floorCharge)}</TableCell>
              </TableRow>
            ) : null}
          </TableBody>
        </Table>

        {/* Totals Summary Box */}
        <KeepTogether>
          <View style={styles.totalsWrap}>
            <View style={{ ...styles.totalsBox, padding: 6 }}>
              <View style={styles.totalRow}>
                <FormeText style={styles.totalLabel}>Sub Total</FormeText>
                <FormeText style={styles.totalValue}>{formatINR(totals.subTotal + totals.floorCharge)}</FormeText>
              </View>
              {totals.discount > 0 ? (
                <View style={styles.totalRow}>
                  <FormeText style={styles.totalLabel}>Discount</FormeText>
                  <FormeText style={styles.totalValue}>{`- ${formatINR(totals.discount)}`}</FormeText>
                </View>
              ) : null}
              <View style={styles.totalRow}>
                <FormeText style={styles.totalLabel}>{`GST (${q.gstPercent}%)`}</FormeText>
                <FormeText style={styles.totalValue}>{formatINR(totals.gst)}</FormeText>
              </View>
              <View style={styles.grandRow}>
                <FormeText style={styles.grandLabel}>Gross Total</FormeText>
                <FormeText style={styles.grandValue}>{formatINR(totals.gross)}</FormeText>
              </View>
              {q.advance > 0 ? (
                <>
                  <View style={styles.totalRow}>
                    <FormeText style={styles.totalLabel}>Advance Expected</FormeText>
                    <FormeText style={styles.totalValue}>{formatINR(q.advance)}</FormeText>
                  </View>
                  <View style={styles.balanceRow}>
                    <FormeText style={styles.balanceLabel}>Balance Payable</FormeText>
                    <FormeText style={styles.balanceLabel}>{formatINR(totals.balance)}</FormeText>
                  </View>
                </>
              ) : null}
            </View>
          </View>

          <View style={styles.wordsBox}>
            <FormeText style={styles.wordsText}>
              <FormeText style={{ fontWeight: 700 }}>Amount in Words: </FormeText>
              {amountInWords(totals.gross)}
            </FormeText>
          </View>
        </KeepTogether>

        {/* Bank Details + UPI QR */}
        {settings.showBankDetails ? (
          <KeepTogether>
            <View style={styles.bottomRow}>
              <View style={styles.bankBox}>
                <PdfCard variant="muted" padding="sm">
                  <FormeText style={styles.sectionLabel}>Bank & Payment Details</FormeText>
                  <KeyValue
                    size="sm"
                    labelFlex={0.65}
                    boldValue
                    items={[
                      { key: 'Account Name', value: bank.accountName || '—' },
                      { key: 'Bank / Branch', value: [bank.bank, bank.branch].filter(Boolean).join(', ') || '—' },
                      { key: 'Account No.', value: `${bank.accountNumber || '—'} (${bank.accountType})` },
                      { key: 'IFSC Code', value: bank.ifsc || '—' },
                      { key: 'UPI / GPay', value: bank.upi || '—' },
                    ]}
                  />
                </PdfCard>
              </View>
              {settings.showUpiQr && upiUri ? (
                <View style={styles.qrBox}>
                  <PdfQRCode
                    value={upiUri}
                    size={64}
                    color={theme.colors.primary}
                    caption={q.advance > 0 ? `Pay Adv. ${formatINR(q.advance)}` : 'Scan to Pay UPI'}
                  />
                </View>
              ) : null}
            </View>
          </KeepTogether>
        ) : null}

        {/* Terms & Conditions + Signatory Block */}
        <KeepTogether>
          <View style={styles.termsSigRow}>
            <View style={styles.termsCol}>
              {termsLines.length > 0 ? (
                <Section spacing="none" padding="none">
                  <FormeText style={styles.sectionLabel}>Terms & Conditions</FormeText>
                  <Stack gap="none">
                    {termsLines.map((line, idx) => (
                      <FormeText key={idx} style={styles.termsText}>
                        {line}
                      </FormeText>
                    ))}
                  </Stack>
                </Section>
              ) : (
                <FormeText style={styles.termsText}>
                  We assure you of safe, timely, and professional relocation services.
                </FormeText>
              )}
            </View>
            <View style={styles.sigCol}>
              <PdfSignatureBlock
                variant="single"
                label={`For ${co.name}`}
                name={settings.signatoryName || co.ownerName || ''}
                title={settings.signatoryTitle || 'Authorised Signatory'}
                style={{ marginTop: 0, marginBottom: 0 }}
              />
            </View>
          </View>
        </KeepTogether>

        {/* Optional Page 2: CFT Inventory & Vehicle Utilization */}
        {hasCftPage ? (
          <>
            <PageBreak />
            <View style={styles.pageTwoTitleRow}>
              <View>
                <Heading level={3} noMargin color="primary">
                  Inventory & Volume Summary (CFT)
                </Heading>
                <FormeText style={styles.companyMetaText}>
                  {`Ref: ${q.number || '—'}  |  ${clientDisplayName}  |  ${formatRoute(q.fromCity, q.toCity)}`}
                </FormeText>
              </View>
              <Badge label={`${cft.toFixed(1)} CFT`} variant="primary" size="md" />
            </View>

            <PdfCard variant="muted" padding="sm" style={{ marginBottom: 12 }}>
              <FormeText style={styles.sectionLabel}>Vehicle Capacity & Utilization</FormeText>
              <KeyValue
                size="sm"
                labelFlex={1}
                boldValue
                items={[
                  { key: 'Selected Vehicle', value: q.vehicleName || 'TBD' },
                  { key: 'Cover Type', value: q.coverType || '—' },
                  {
                    key: 'Vehicle Capacity',
                    value: chosenVehicle ? `${chosenVehicle.capacityCft} CFT` : 'Not specified',
                  },
                  {
                    key: 'Total Estimated Volume',
                    value: `${cft.toFixed(1)} CFT${chosenVehicle ? ` (${utilPct}% utilized)` : ''}`,
                    valueColor: utilPct > 100 ? 'destructive' : 'primary',
                  },
                  {
                    key: 'Floor & Lift Access',
                    value: `Load: F${q.loadingFloor} (${q.loadingLift ? 'Lift' : 'No lift'})  |  Deliver: F${q.deliveryFloor} (${q.deliveryLift ? 'Lift' : 'No lift'})`,
                  },
                ]}
              />
              {chosenVehicle && cft > 0 ? (
                <View style={styles.utilBarTrack}>
                  <View style={styles.utilBarFill} />
                </View>
              ) : null}
            </PdfCard>

            {q.lines.length > 0 ? (
              <>
                <FormeText style={styles.sectionLabel}>
                  {`Itemised Inventory List (${q.lines.length} items)`}
                </FormeText>
                <Table variant="striped">
                  <TableHeader>
                    <TableRow>
                      <TableCell header width="8%">#</TableCell>
                      <TableCell header width="50%">Item Description</TableCell>
                      <TableCell header width="12%" align="right">Qty</TableCell>
                      <TableCell header width="15%" align="right">CFT Each</TableCell>
                      <TableCell header width="15%" align="right">Total CFT</TableCell>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {q.lines.map((line, idx) => (
                      <TableRow key={line.id}>
                        <TableCell width="8%">{String(idx + 1)}</TableCell>
                        <TableCell width="50%">{line.name || 'Item'}</TableCell>
                        <TableCell width="12%" align="right">{String(line.qty)}</TableCell>
                        <TableCell width="15%" align="right">{line.cftEach.toFixed(1)}</TableCell>
                        <TableCell width="15%" align="right">{(line.qty * line.cftEach).toFixed(1)}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                  <TableFooter>
                    <TableRow>
                      <TableCell footer width="8%"> </TableCell>
                      <TableCell footer width="50%">Total Estimated Volume</TableCell>
                      <TableCell footer width="12%" align="right">
                        {String(q.lines.reduce((sum, l) => sum + l.qty, 0))}
                      </TableCell>
                      <TableCell footer width="15%" align="right"> </TableCell>
                      <TableCell footer width="15%" align="right">{`${linesCft.toFixed(1)} CFT`}</TableCell>
                    </TableRow>
                  </TableFooter>
                </Table>
                {q.manualCft > 0 && q.manualCft !== linesCft ? (
                  <Text variant="xs" color="mutedForeground" style={{ marginTop: 6 }}>
                    {`Note: Manual volume override of ${q.manualCft.toFixed(1)} CFT is applied for vehicle sizing.`}
                  </Text>
                ) : null}
              </>
            ) : (
              <PdfCard variant="bordered" padding="md">
                <Text variant="sm" color="mutedForeground" noMargin>
                  {`Total volume was entered manually as ${cft.toFixed(1)} CFT. No itemised rows were added to this quotation.`}
                </Text>
              </PdfCard>
            )}

            <View style={{ marginTop: 18 }}>
              <PdfSignatureBlock
                variant="double"
                signers={[
                  { label: 'Customer Acknowledgement', name: clientDisplayName, title: 'Date / Signature' },
                  {
                    label: `For ${co.name}`,
                    name: settings.signatoryName || co.ownerName || '',
                    title: settings.signatoryTitle || 'Surveyor / Authorised Signatory',
                  },
                ]}
              />
            </View>
          </>
        ) : null}
      </Page>
    </Document>
  );
}

export function QuotationPdfDocument(props: QuotationPdfDocumentProps) {
  const theme = getPdfTheme(props.settings.theme);
  return (
    <PdfcnThemeProvider theme={theme}>
      <QuotationPdfContent {...props} />
    </PdfcnThemeProvider>
  );
}
