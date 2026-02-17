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

@Entity('iap_receipts')
@Index(['player_id', 'store_transaction_id'], { unique: true })
export class IapReceipt {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'uuid' })
  player_id: string;

  @Column({ type: 'text' })
  product_id: string;

  @Column({
    type: 'enum',
    enum: ['google_play', 'app_store'],
  })
  store: string;

  @Column({ type: 'text' })
  store_transaction_id: string;

  @Column({ type: 'text' })
  receipt_data: string;

  @Column({
    type: 'enum',
    enum: ['pending', 'validated', 'failed', 'refunded'],
    default: 'pending',
  })
  status: string;

  @Column({ type: 'int' })
  cauris_amount: number;

  @Column({ type: 'jsonb', nullable: true })
  validation_response: Record<string, any>;

  @CreateDateColumn()
  created_at: Date;

  @ManyToOne(() => Player)
  @JoinColumn({ name: 'player_id' })
  player: Player;
}
