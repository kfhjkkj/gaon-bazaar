import { ShopKind } from './models';

/** Emoji shown instead of a photo until shops upload their own pictures. */
export const KIND_EMOJI: Record<ShopKind, string> = {
  Restaurant: '🍛',
  Grocery: '🛒',
  Sweets: '🍬',
};

/** Soft background colour behind the emoji, one per kind. */
export const KIND_COLOR: Record<ShopKind, string> = {
  Restaurant: '#FFE3C7',
  Grocery: '#DDF3DC',
  Sweets: '#FFDDE6',
};
