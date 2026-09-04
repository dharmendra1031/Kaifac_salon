import type { Dispatch, SetStateAction } from 'react';
import type { PosAppointmentSummary, PosCatalogItem, PosSaleDraft } from '../../core/types';
import type { PosCheckoutCopy } from '../../shared/types/posCopy';
import { errorMessage } from '../../shared/utils/errors';
import { posItemKey, type PosItemIdentity } from '../../shared/utils/itemTypes';
import { mergeCatalogItems } from '../catalog/catalogUtils';
import { searchCatalog } from '../catalog/catalogApi';
import type { SelectedCustomer } from '../customers/customerTypes';
import { parseEntityId } from '../../shared/utils/entityIds';
import { loadAppointmentDetails } from './appointmentApi';

interface AppointmentCheckoutFlowOptions {
  accessToken: string;
  addItem: (item: PosCatalogItem) => void;
  appointments: PosAppointmentSummary[];
  beginDetailsRequest: () => number;
  catalog: PosCatalogItem[];
  changeQuantity: (item: PosItemIdentity, quantity: number) => void;
  copy: PosCheckoutCopy;
  defaultWalkIn: boolean;
  draft: PosSaleDraft;
  isDetailsRequestCurrent: (sequence: number) => boolean;
  reconcileCatalog: (items: PosCatalogItem[]) => void;
  selectedAppointmentId: number | null;
  selectedCustomer: SelectedCustomer | null;
  setCatalog: Dispatch<SetStateAction<PosCatalogItem[]>>;
  setContextNotice: Dispatch<SetStateAction<string | null>>;
  setError: Dispatch<SetStateAction<string | null>>;
  setIsCustomerPanelOpen: Dispatch<SetStateAction<boolean>>;
  setIsLoadingAppointmentDetails: Dispatch<SetStateAction<boolean>>;
  setLineEmployeeIds: Dispatch<SetStateAction<Record<string, number>>>;
  setSelectedAppointmentId: Dispatch<SetStateAction<number | null>>;
  applyCustomerIdentity: (
    customerId: number | null,
    code: string,
    name: string,
    mobile: string | null,
  ) => void;
}

/** Coordinates appointment selection with customer, catalog, and cart state. */
export function useAppointmentCheckoutFlow(options: AppointmentCheckoutFlowOptions) {
  async function selectAppointment(appointmentId: string) {
    const requestSequence = options.beginDetailsRequest();
    options.setContextNotice(null);
    if (!appointmentId) {
      options.setSelectedAppointmentId(null);
      options.setIsLoadingAppointmentDetails(false);
      return;
    }

    const numericAppointmentId = parseEntityId(appointmentId);
    if (numericAppointmentId === null) {
      options.setError(options.copy.appointmentDetailsFailed);
      return;
    }
    const summary = options.appointments.find((item) => item.id === numericAppointmentId);
    const normalizedGuestMobile = options.draft.guestMobile.trim();
    const isDifferentCustomer =
      summary &&
      (options.selectedCustomer
        ? options.selectedCustomer.id !== summary.customerId
        : !options.defaultWalkIn &&
          Boolean(
            (normalizedGuestMobile &&
              normalizedGuestMobile !== (summary.customerMobile ?? '').trim()) ||
              (options.draft.guestName.trim() !== '' &&
                options.draft.guestName.trim() !== summary.customerDisplayName.trim()),
          ));

    if (isDifferentCustomer) {
      const hasBenefitLines = options.draft.lines.some(
        (line) => line.type === 'MEMBERSHIP' || line.type === 'PACKAGE',
      );
      if (hasBenefitLines) {
        options.setError(options.copy.appointmentCustomerConflict);
        return;
      }
      const confirmation = options.copy.appointmentCustomerChangeConfirm.replace(
        '{customer}',
        summary.customerDisplayName,
      );
      if (!window.confirm(confirmation)) return;
    }

    options.setIsLoadingAppointmentDetails(true);
    try {
      const details = await loadAppointmentDetails(options.accessToken, numericAppointmentId);
      if (!options.isDetailsRequestCurrent(requestSequence)) return;

      // Appointment details are also used by the Admin workspace and therefore include
      // cancelled service history. POS billing intentionally uses only active service rows.
      const billableServices = details.services.filter(
        (service) =>
          String((service as typeof service & { status?: unknown }).status ?? '').toUpperCase() !==
          'CANCELLED',
      );
      const appointmentServiceIds = new Set(billableServices.map((service) => service.serviceId));
      const incompatibleService = options.draft.lines.find(
        (line) => line.type === 'SERVICE' && !appointmentServiceIds.has(line.id),
      );
      if (incompatibleService) {
        throw new Error(
          'Remove service lines that are not part of the appointment before attaching it.',
        );
      }

      const missingServices = billableServices.filter(
        (service) =>
          !options.catalog.some(
            (candidate) => candidate.type === 'SERVICE' && candidate.id === service.serviceId,
          ),
      );
      const missingResults =
        missingServices.length === 0
          ? []
          : await Promise.all(
              missingServices.map((service) =>
                searchCatalog(options.accessToken, details.branchId, service.serviceCode),
              ),
            );
      if (!options.isDetailsRequestCurrent(requestSequence)) return;

      const resolvedMissing = missingResults
        .flat()
        .filter(
          (item) =>
            item.type === 'SERVICE' &&
            billableServices.some((service) => service.serviceId === item.id),
        );
      const unresolvedService = missingServices.find(
        (service) => !resolvedMissing.some((item) => item.id === service.serviceId),
      );
      if (unresolvedService) {
        throw new Error(
          `${options.copy.appointmentDetailsFailed} (${unresolvedService.serviceCode})`,
        );
      }

      const appointmentCatalog = mergeCatalogItems(options.catalog, resolvedMissing);
      if (appointmentCatalog.length !== options.catalog.length) {
        options.setCatalog(appointmentCatalog);
        options.reconcileCatalog(appointmentCatalog);
      }

      options.applyCustomerIdentity(
        details.customerId,
        details.customerCode ?? '',
        details.customerDisplayName,
        details.customerMobile,
      );
      billableServices.forEach((service) => {
        const item = appointmentCatalog.find(
          (candidate) => candidate.type === 'SERVICE' && candidate.id === service.serviceId,
        );
        if (!item) return;
        const existingLine = options.draft.lines.find(
          (line) => line.type === 'SERVICE' && line.id === item.id,
        );
        if (!existingLine) options.addItem(item);
        options.changeQuantity(item, service.quantity);
      });
      options.setLineEmployeeIds((current) => {
        const next = { ...current };
        billableServices.forEach((service) => {
          const primary =
            service.employees.find((employee) => employee.isPrimary) ?? service.employees[0];
          const lineKey = posItemKey({ type: 'SERVICE', id: service.serviceId });
          if (primary) next[lineKey] = primary.employeeId;
          else delete next[lineKey];
        });
        return next;
      });

      // Appointment link ko tabhi commit karo jab details, identity aur service mapping
      // successfully reconcile ho chuke hon. Isse quote engine half-applied context nahi dekhta.
      options.setSelectedAppointmentId(numericAppointmentId);
      options.setError(null);
      options.setContextNotice(options.copy.appointmentServicesAdded);
      options.setIsCustomerPanelOpen(false);
    } catch (caught: unknown) {
      if (options.isDetailsRequestCurrent(requestSequence)) {
        options.setContextNotice(errorMessage(caught, options.copy.appointmentDetailsFailed));
      }
    } finally {
      if (options.isDetailsRequestCurrent(requestSequence)) {
        options.setIsLoadingAppointmentDetails(false);
      }
    }
  }

  return { selectAppointment };
}
