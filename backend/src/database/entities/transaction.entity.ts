import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  ManyToOne,
  JoinColumn,
  CreateDateColumn,
  Index,
} from 'typeorm';
import { Player } from './player.entity';

@Entity('transactions')
@Index(['player_id', 'created_at'])
export class Transaction {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'uuid' })
  player_id: string;

  @Column({
    type: 'enum',
    enum: [
      'level_reward',
      'mamie_reward',
      'daily_login',
      'iap_purchase',
      'market_budget',
      'shop_purchase',
      'friend_gift',
      'achievement',
      'ad_reward',
      'credit_mamie',
      'event_reward',
      'power_up_purchase',
      'vip_purchase',
      'vip_daily_bonus',
      'mobile_money_purchase',
      'cauris_pack_purchase',
    ],
  })
  type: string;

  @Column({ type: 'int' })
  amount: number; // Positive for earnings, negative for spending

  @Column({ type: 'int' })
  balance_after: number;

  @Column({ type: 'text', nullable: true })
  description: string;

  @Column({ type: 'jsonb', nullable: true })
  metadata: Record<string, any>;

  @CreateDateColumn()
  created_at: Date;

  // Relations
  @ManyToOne(() => Player, (player) => player.transactions)
  @JoinColumn({ name: 'player_id' })
  player: Player;
}
