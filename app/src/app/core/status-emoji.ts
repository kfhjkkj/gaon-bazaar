import { OrderStatus } from './models';

/** One emoji per order status, shown on the tracking banner and in the order list. */
export const STATUS_EMOJI: Record<OrderStatus, string> = {
  Placed: '🕒',
  Accepted: '👍',
  Preparing: '👨‍🍳',
  Ready: '🛍️',
  RiderAssigned: '🛵',
  PickedUp: '🛵',
  Delivered: '🎉',
  Collected: '🎉',
  Rejected: '❌',
  Cancelled: '❌',
};
