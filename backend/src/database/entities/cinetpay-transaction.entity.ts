import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  ManyToOne,
  JoinColumn,
  CreateDateColumn,
  UpdateDateColumn,
  Index,
} from 'typeorm';
import { Player } from './player.entity';

@Entity('cinetpay_transactions')
@Index(['transaction_id'], { unique: true })
export class CinetPayTransaction {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'uuid' })
  player_id: string;

  @Column({ type: 'text' })
  transaction_id: string;

  @Column({ type: 'text' })
  product_id: string;

  @Column({ type: 'int' })
  amount_xof: number;

  @Column({ type: 'int' })
  cauris_amount: number;

  @Column({
    type: 'enum',
    enum: ['orange_money', 'mtn_momo', 'wave', 'other'],
  })
  payment_method: string;

  @Column({
    type: 'enum',
    enum: ['pending', 'completed', 'failed', 'cancelled', 'refunded'],
    default: 'pending',
  })
  status: string;

  @Column({ type: 'jsonb', nullable: true })
  webhook_data: Record<string, any>;

  @CreateDateColumn()
  created_at: Date;

  @UpdateDateColumn()
  updated_at: Date;

  @ManyToOne(() => Player)
  @JoinColumn({ name: 'player_id' })
  player: Player;
}
